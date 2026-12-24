import { api } from '../api.js';
import { setProject } from '../state.js';

export function renderNewProject(root) {
  root.innerHTML = `<form class="card narrow" id="f" novalidate>
    <h2 class="upper">Новый проект</h2>
    <label for="n">Название</label><input id="n" placeholder="Интернет-магазин" maxlength="100">
    <label for="r">Репозиторий (GitHub, GitLab или Bitbucket)</label><input id="r" placeholder="https://github.com/team/shop">
    <p class="hint" style="text-align:center">Вы станете админом проекта. Код приглашения создаётся на экране «Участники».</p>
    <div class="err" id="err" hidden></div>
    <div class="row"><a class="btn grow" href="#projects">Отмена</a><button class="btn olive grow" id="ok">Создать проект</button></div></form>`;
  const err = root.querySelector('#err');
  root.querySelector('#f').addEventListener('submit', async e => {
    e.preventDefault();
    const name = root.querySelector('#n').value.trim(), repoUrl = root.querySelector('#r').value.trim();
    err.hidden = true;
    const bad = !name ? 'Введите название проекта.'
      : repoUrl && !/^https:\/\/(www\.)?(github\.com|gitlab\.com|bitbucket\.org)\/[^\/\s]+\/[^\s]+$/i.test(repoUrl) ? 'Ссылка должна вести на репозиторий GitHub, GitLab или Bitbucket, например https://github.com/владелец/репозиторий.' : '';
    if (bad) { err.textContent = bad; err.hidden = false; return; }
    try {
      const p = await api.post('/api/projects', { name, repoUrl: repoUrl || null });
      setProject(p.id);
      location.hash = '#projects';
    } catch (ex) { err.textContent = ex.message; err.hidden = false; }
  });
}
