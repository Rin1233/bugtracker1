import { state, loadProjects } from './state.js';
import { renderHeader } from './components/header.js';

// Адреса вида #projects или #ticket/<id>: первая часть имя маршрута, остальные параметры.
const routes = {};

export function route(name, handler, { isPublic = false } = {}) { routes[name] = { handler, isPublic }; }

export function go(hash) {
  if (location.hash === hash) render(); else location.hash = hash;
}

async function render() {
  const [name, ...params] = (location.hash.slice(1) || 'projects').split('/');
  const root = document.getElementById('app');
  const found = routes[name];

  if (!found) {
    root.innerHTML = '<div class="card empty"><h2>Страница не найдена</h2><p><a class="btn olive" href="#projects">К проектам</a></p></div>';
    return;
  }
  if (!found.isPublic && !state.user) { location.hash = '#login'; return; }
  if (name === 'login' && state.user) { location.hash = '#projects'; return; }

  try {
    if (!found.isPublic) { await loadProjects(); renderHeader(); } // актуальные проекты и роль
    await found.handler(root, params);
  } catch (e) {
    if (e.status === 401) { state.user = null; renderHeader(); location.hash = '#login'; return; }
    root.innerHTML = '<div class="card empty"><h2>Не удалось загрузить страницу</h2><p class="hint"></p><p><a class="btn olive" href="#projects">К проектам</a></p></div>';
    root.querySelector('.hint').textContent = e.message;
  }
}

export function start() {
  window.addEventListener('hashchange', render);
  render();
}
