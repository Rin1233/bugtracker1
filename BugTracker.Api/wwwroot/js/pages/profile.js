import { api } from '../api.js';
import { state } from '../state.js';
import { esc } from '../utils.js';
import { renderHeader } from '../components/header.js';

export function renderProfile(root) {
  root.innerHTML = `<form class="card narrow" id="f" novalidate><h2>Профиль</h2>
    <label for="n">Имя</label><input id="n" value="${esc(state.user.name)}" maxlength="100" autocomplete="name">
    <label for="e">Эл. почта</label><input id="e" type="email" value="${esc(state.user.email)}" autocomplete="email">
    <label for="p">Новый пароль</label><input id="p" type="password" placeholder="Оставьте пустым, чтобы не менять" autocomplete="new-password">
    <div class="err" id="err" hidden></div><p class="note" id="okmsg" hidden>Изменения сохранены.</p>
    <div class="row mt"><a class="btn grow" href="#projects">Назад</a><button class="btn olive grow">Сохранить</button></div></form>`;
  const err = root.querySelector('#err'), okmsg = root.querySelector('#okmsg');
  root.querySelector('#f').addEventListener('submit', async e => {
    e.preventDefault(); err.hidden = true; okmsg.hidden = true;
    const pw = root.querySelector('#p').value;
    try {
      state.user = await api.put('/api/me', { name: root.querySelector('#n').value.trim(), email: root.querySelector('#e').value.trim(), newPassword: pw || null });
      renderHeader(); okmsg.hidden = false; root.querySelector('#p').value = '';
    } catch (ex) { err.textContent = ex.message; err.hidden = false; }
  });
}
