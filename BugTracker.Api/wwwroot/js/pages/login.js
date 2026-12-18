import { api } from '../api.js';
import { state } from '../state.js';
import { renderHeader } from '../components/header.js';

export function renderLogin(root) {
  let registering = false;
  draw();

  function draw() {
    root.innerHTML = `
      <form class="card narrow" id="f" novalidate>
        <div class="row">
          <button type="button" class="btn ${registering ? '' : 'ac'}" data-m="0">Вход</button>
          <button type="button" class="btn ${registering ? 'ac' : ''}" data-m="1">Регистрация</button>
        </div>
        ${registering ? '<label for="name">Имя</label><input id="name" placeholder="Мария Ковалёва" autocomplete="name">' : ''}
        <label for="email">Эл. почта</label><input id="email" type="email" placeholder="name@gmail.com" autocomplete="email">
        <label for="password">Пароль</label>
        <input id="password" type="password" placeholder="Не короче 8 символов" autocomplete="${registering ? 'new-password' : 'current-password'}">
        <div class="err" id="err" hidden></div>
        <p><button class="btn olive block" id="go">${registering ? 'Зарегистрироваться' : 'Войти'}</button></p>
      </form>`;
    root.querySelectorAll('[data-m]').forEach(b => b.addEventListener('click', () => { registering = b.dataset.m === '1'; draw(); }));
    root.querySelector('#f').addEventListener('submit', onSubmit);
  }

  async function onSubmit(e) {
    e.preventDefault();
    const err = root.querySelector('#err'), go = root.querySelector('#go');
    const email = root.querySelector('#email').value.trim();
    const password = root.querySelector('#password').value;
    const body = registering ? { name: root.querySelector('#name').value.trim(), email, password } : { email, password };
    err.hidden = true; go.disabled = true;
    try {
      state.user = await api.post(registering ? '/api/auth/register' : '/api/auth/login', body);
      renderHeader();
      location.hash = '#projects';
    } catch (ex) {
      err.textContent = ex.message; err.hidden = false;
    } finally { go.disabled = false; }
  }
}
