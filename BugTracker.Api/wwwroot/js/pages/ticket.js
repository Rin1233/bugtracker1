import { api, isMock } from '../api.js';
import { state, setProject } from '../state.js';
import { esc } from '../utils.js';
import { STATUS, PRIORITIES } from '../labels.js';
import { fmtDate, fmtSize, prio, timeAgo, openModal, todayIso } from '../ui.js';
import { renderHeader } from '../components/header.js';

const COMMIT_RE = /^https:\/\/(www\.)?(github\.com|gitlab\.com|bitbucket\.org)\/[^\s?#]+\/commits?\/[0-9a-f]{7,40}$/i;

export async function renderTicket(root, [id]) {
  const t = await api.get(`/api/tickets/${id}`);
  if (state.projectId !== t.projectId) { setProject(t.projectId); renderHeader(); }
  const role = t.role;
  const mine = t.assignees.some(a => a.id === state.user.id);
  // После сохранения страница перерисовывается; msg показывается в правой колонке на несколько секунд.
  const reload = async msg => { await renderTicket(root, [id]); if (msg) flash(root, msg); };
  const act = async (fn) => { try { await fn(); await reload(); } catch (e) { alert(e.message); } };

  const attachments = t.attachments.length ? t.attachments.map(a => {
    const name = `${esc(a.fileName)} (${fmtSize(a.size)})`;
    return `<span class="chip">${isMock() ? name : `<a href="/api/attachments/${esc(a.id)}" target="_blank" rel="noopener">${name}</a>`}${
      role === 'Tester' || role === 'Admin' ? `<button class="x" data-del="${esc(a.id)}" aria-label="Убрать вложение">x</button>` : ''}</span>`;
  }).join('') : '<p class="hint">Вложений нет.</p>';

  const commits = t.commits.length
    ? t.commits.map(c => `<p><a class="ul" href="${esc(c.url)}" target="_blank" rel="noopener">${esc(c.url)}</a></p>`).join('')
    : '<p class="note">Не прикреплён</p>';

  const comments = t.comments.map(c => `<div class="cmt"><b style="font-weight:400">${esc(c.author)}</b><small>${esc(timeAgo(c.createdAt))}</small><br>${esc(c.text)}</div>`).join('')
    || '<p class="hint">Комментариев пока нет.</p>';

  let actions = '';
  if (role === 'Tester') {
    const can = t.status === 'InReview';
    actions = `<button class="btn block" id="reject" ${can ? '' : 'disabled'}>Вернуть в разработку</button>
      <button class="btn olive block" id="accept" ${can ? '' : 'disabled'}>Подтвердить исправление</button>
      ${can ? '' : '<p class="hint">Доступно, когда тикет на проверке.</p>'}`;
  } else if (role === 'Admin') {
    actions = `<label for="prio">Приоритет</label><select id="prio"><option value="">Не задан</option>${PRIORITIES.map(p =>
        `<option value="${p}" ${t.priority === p ? 'selected' : ''}>${p}</option>`).join('')}</select>
      <button class="btn olive block" id="save" style="margin-top:8px" hidden>Сохранить приоритет</button>
      <label for="dl">Дедлайн</label><input id="dl" type="date" min="${todayIso()}" value="${esc(t.deadline ?? '')}">
      <p class="hint">Дедлайн сохраняется сразу после выбора даты.</p>
      <div class="err" id="serr" hidden></div>
      <button class="btn block" id="assign" style="margin-top:8px">Назначить ответственного</button>
      <p class="hint">Ответственные сохраняются после «Подтвердить» в окне выбора.</p>`;
  } else if (role === 'Developer') {
    const canTake = !mine && (t.status === 'New' || t.status === 'InProgress');
    const canCommit = mine && (t.status === 'New' || t.status === 'InProgress');
    actions = `<label class="chk"><input type="checkbox" id="take" ${mine ? 'checked disabled' : ''} ${canTake || mine ? '' : 'disabled'}> Приступить к исправлению</label>
      <p class="note">${mine ? 'Тикет закреплён за вами.' : 'Тикет закрепится за вами.'}</p>
      <button class="btn olive block" id="commit" ${canCommit ? '' : 'disabled'}>Прикрепить коммит</button>
      ${mine && !canCommit ? '<p class="hint">Коммит уже прикреплён: тикет на проверке или закрыт.</p>' : ''}`;
  }

  root.innerHTML = `<div class="pagehead"><a class="btn olive" href="#tickets">‹ Назад</a><h1>#${esc(t.number)} ${esc(t.title)}</h1></div>
    <div class="tgrid">
      <div class="card">
        <div class="descr">${esc(t.description) || '<span class="hint">Описание не заполнено.</span>'}</div>
        <div class="sec"><h3>Вложения</h3>${attachments}</div>
        <div class="sec"><h3>Коммит с исправлением</h3>${commits}</div>
        <div class="sec line"><h3>Комментарии</h3>${comments}</div>
        <div class="row mt" style="flex-wrap:nowrap"><input id="ctext" class="grow" placeholder="Написать комментарий" maxlength="2000"><button class="btn" id="csend">Отправить</button></div>
      </div>
      <aside class="card side">
        <span class="k">Статус</span><span><span class="pill">${esc(STATUS[t.status] ?? t.status)}</span></span>
        <span class="k">Приоритет</span><span>${prio(t.priority)}</span>
        <span class="k">Дедлайн</span><span>${fmtDate(t.deadline)}</span>
        <span class="k">Ответственные</span><span>${t.assignees.length ? esc(t.assignees.map(a => a.name).join(', ')) : '–'}</span>
        ${actions ? `<hr>${actions}` : ''}
      </aside></div>`;

  const $ = s => root.querySelector(s);
  root.querySelectorAll('[data-del]').forEach(b => b.addEventListener('click', () => act(() => api.del(`/api/attachments/${b.dataset.del}`))));
  $('#csend').addEventListener('click', () => {
    const text = $('#ctext').value.trim();
    if (text) act(() => api.post(`/api/tickets/${id}/comments`, { text }));
  });
  $('#ctext').addEventListener('keydown', e => { if (e.key === 'Enter') $('#csend').click(); });

  $('#accept')?.addEventListener('click', () => act(() => api.post(`/api/tickets/${id}/accept`)));
  $('#reject')?.addEventListener('click', () => act(() => api.post(`/api/tickets/${id}/reject`)));
  $('#take')?.addEventListener('change', e => { if (e.target.checked) act(() => api.post(`/api/tickets/${id}/take`)); });
  // Приоритет: кнопка «Сохранить приоритет» появляется, когда значение изменено. Дедлайн: сохраняется сразу при выборе даты.
  const saveTicket = async (body, okMsg, onFail) => {
    const er = $('#serr'); er.hidden = true;
    try { await api.put(`/api/tickets/${id}`, body); await reload(okMsg); }
    catch (e) { er.textContent = e.message; er.hidden = false; onFail?.(); }
  };
  $('#prio')?.addEventListener('change', () => { $('#save').hidden = $('#prio').value === (t.priority ?? ''); });
  $('#save')?.addEventListener('click', () => saveTicket({ priority: $('#prio').value || null, deadline: t.deadline ?? null }, 'Приоритет сохранён.'));
  $('#dl')?.addEventListener('change', () =>
    saveTicket({ priority: t.priority ?? null, deadline: $('#dl').value || null }, 'Дедлайн сохранён.', () => { $('#dl').value = t.deadline ?? ''; }));
  $('#assign')?.addEventListener('click', () => openAssign(t, reload));
  $('#commit')?.addEventListener('click', () => openCommit(id, reload));
}

function openCommit(id, reload) {
  const m = openModal(`<h2>Прикрепить коммит</h2><label for="cu">Ссылка на коммит (GitHub, GitLab или Bitbucket)</label>
    <input id="cu" placeholder="https://github.com/team/shop/commit/a3f9c21" autocomplete="off">
    <div class="err" id="cerr" hidden></div>
    <div class="row end mt"><button class="btn" id="cc">Отмена</button><button class="btn olive" id="cok" disabled>Подтвердить</button></div>`);
  const input = m.el.querySelector('#cu'), ok = m.el.querySelector('#cok'), err = m.el.querySelector('#cerr');
  input.addEventListener('input', () => {
    const v = input.value.trim(), valid = COMMIT_RE.test(v);
    ok.disabled = !valid;
    err.textContent = 'Ссылка должна вести на коммит в GitHub, GitLab или Bitbucket, например https://github.com/владелец/репозиторий/commit/хеш.';
    err.hidden = valid || v.length < 8;
  });
  m.el.querySelector('#cc').addEventListener('click', m.close);
  ok.addEventListener('click', async () => {
    try { await api.post(`/api/tickets/${id}/commit`, { url: input.value.trim() }); m.close(); await reload('Коммит прикреплён, тикет передан на проверку.'); }
    catch (e) { err.textContent = e.message; err.hidden = false; }
  });
}

async function openAssign(t, reload) {
  const members = (await api.get(`/api/projects/${t.projectId}/members`)).filter(x => x.role === 'Developer');
  const chosen = new Set(t.assignees.map(a => a.id));
  const m = openModal(`<h2>Назначить ответственных</h2><p class="hint">Можно выбрать несколько разработчиков.</p>
    ${members.length ? members.map(x => `<label class="chk"><input type="checkbox" value="${esc(x.userId)}" ${chosen.has(x.userId) ? 'checked' : ''}> ${esc(x.name)}</label>`).join('')
      : '<p class="hint">В проекте пока нет разработчиков. Назначьте роль на экране «Участники».</p>'}
    <div class="err" id="aerr" hidden></div>
    <div class="row end mt"><button class="btn" id="ac">Отмена</button><button class="btn olive" id="aok">Подтвердить</button></div>`);
  m.el.querySelector('#ac').addEventListener('click', m.close);
  m.el.querySelector('#aok').addEventListener('click', async () => {
    const userIds = [...m.el.querySelectorAll('input:checked')].map(i => i.value);
    try { await api.put(`/api/tickets/${t.id}/assignees`, { userIds }); m.close(); await reload('Ответственные сохранены.'); }
    catch (e) { const er = m.el.querySelector('#aerr'); er.textContent = e.message; er.hidden = false; }
  });
}

function flash(root, text) {
  const side = root.querySelector('.side');
  if (!side) return;
  const p = document.createElement('p');
  p.className = 'note';
  p.setAttribute('role', 'status');
  p.textContent = text;
  side.prepend(p);
  setTimeout(() => p.remove(), 3500);
}
