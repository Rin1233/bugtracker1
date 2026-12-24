import { api } from '../api.js';
import { setProject } from '../state.js';

export function renderJoin(root) {
  root.innerHTML = `<form class="card narrow" id="f" novalidate>
    <h2>Присоединиться к проекту</h2>
    <label for="c">Код приглашения</label><input id="c" class="caps" placeholder="BUG-7K2Q" autocomplete="off">
    <p class="hint">Регистр букв не важен. Код одноразовый, его выдаёт админ проекта.</p>
    <div class="err" id="err" hidden></div>
    <div class="row mt"><a class="btn grow" href="#projects">‹ Назад</a><button class="btn olive grow">Присоединиться</button></div></form>`;
  const err = root.querySelector('#err');
  root.querySelector('#f').addEventListener('submit', async e => {
    e.preventDefault();
    const code = root.querySelector('#c').value.trim().toUpperCase();
    err.hidden = true;
    if (!code) { err.textContent = 'Введите код приглашения.'; err.hidden = false; return; }
    try {
      const p = await api.post('/api/projects/join', { code });
      setProject(p.id);
      location.hash = '#projects';
    } catch (ex) { err.textContent = ex.message; err.hidden = false; }
  });
}
