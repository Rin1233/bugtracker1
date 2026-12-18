import { api, isMock } from '../api.js';
import { state, currentProject } from '../state.js';
import { ROLE, ROLE_TITLE } from '../labels.js';
import { esc, initials } from '../utils.js';

const CHECK = '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M6 12.5l4 4 8-9" fill="none" stroke="#56482E" stroke-width="2.6" stroke-linecap="round" stroke-linejoin="round"/></svg>';

export function renderHeader() {
  const header = document.getElementById('header');
  const p = currentProject();
  let role = '';
  if (state.user && p) {
    // В демо-режиме роль можно переключать, чтобы посмотреть экраны всех ролей.
    role = isMock()
      ? `<select class="rolebox" id="mockrole" aria-label="Демо: роль">${Object.keys(ROLE).map(r =>
          `<option value="${r}" ${r === p.role ? 'selected' : ''}>Роль: ${ROLE[r]}</option>`).join('')}</select>`
      : `<span class="rolebox" title="${esc(ROLE_TITLE[p.role] ?? '')}">Роль: ${esc(ROLE[p.role] ?? '')}</span>`;
  }
  header.innerHTML = `<a class="logo" href="#projects"><span class="mark">${CHECK}</span>БагТрекер</a>` + (state.user
    ? `<div class="hnav">${isMock() ? '<span class="demo">демо-режим</span>' : ''}
        <a class="btn olive" href="#projects">Проекты</a>${role}
        <a class="avatar" href="#profile" title="${esc(state.user.name)}">${esc(initials(state.user.name))}</a>
        <button class="btn olive sq" id="logout" aria-label="Выйти" title="Выйти">›</button></div>`
    : '');

  header.querySelector('#mockrole')?.addEventListener('change', e => {
    localStorage.setItem('bt.mockRole', e.target.value);
    window.dispatchEvent(new HashChangeEvent('hashchange')); // перерисовать текущий экран
  });
  header.querySelector('#logout')?.addEventListener('click', async () => {
    try { await api.post('/api/auth/logout'); } catch { /* cookie всё равно сбросим на экране */ }
    state.user = null;
    renderHeader();
    location.hash = '#login';
  });
}
