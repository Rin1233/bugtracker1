import { esc } from './utils.js';

export function fmtDate(d) {
  if (!d) return '–';
  const [y, m, day] = String(d).slice(0, 10).split('-');
  return `${day}.${m}.${y}`;
}

// Сегодняшняя дата по часам пользователя в виде 2026-12-09 (для min у календаря).
export function todayIso() {
  const d = new Date();
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}

export function fmtSize(bytes) {
  return bytes >= 1048576 ? `${(bytes / 1048576).toFixed(1)} МБ` : `${Math.max(1, Math.round(bytes / 1024))} КБ`;
}

export function timeAgo(iso) {
  const s = (Date.now() - new Date(iso).getTime()) / 1000;
  if (s < 60) return 'только что';
  const m = Math.floor(s / 60); if (m < 60) return `${m} мин назад`;
  const h = Math.floor(m / 60); if (h < 24) return `${h} ч назад`;
  const d = Math.floor(h / 24);
  if (d === 1) return 'вчера';
  if (d < 5) return `${d} дня назад`;
  if (d < 30) return `${d} дн. назад`;
  return fmtDate(iso);
}

export function prio(p) {
  return p ? `<span class="prio ${esc(p.toLowerCase())}"><i>!</i>${esc(p)}</span>` : '–';
}

export function pager(page, pages) {
  if (pages <= 1) return '';
  let h = `<nav class="pager" aria-label="Страницы"><button class="pg" data-page="${page - 1}" ${page <= 1 ? 'disabled' : ''} aria-label="Назад">‹</button>`;
  for (let i = 1; i <= pages; i++) h += `<button class="pg ${i === page ? 'on' : ''}" data-page="${i}">${i}</button>`;
  return h + `<button class="pg" data-page="${page + 1}" ${page >= pages ? 'disabled' : ''} aria-label="Вперёд">›</button></nav>`;
}

export function bindPager(root, fn) {
  root.querySelectorAll('.pg[data-page]').forEach(b => b.addEventListener('click', () => fn(Number(b.dataset.page))));
}

// Модальное окно. Возвращает { el, close }. Закрывается по Esc и клику на фон.
export function openModal(html) {
  const ov = document.createElement('div');
  ov.className = 'ov';
  ov.innerHTML = `<div class="card modal" role="dialog" aria-modal="true">${html}</div>`;
  const onKey = e => { if (e.key === 'Escape') close(); };
  function close() { ov.remove(); document.removeEventListener('keydown', onKey); }
  document.addEventListener('keydown', onKey);
  ov.addEventListener('mousedown', e => { if (e.target === ov) close(); });
  document.body.appendChild(ov);
  ov.querySelector('input,select,button')?.focus();
  return { el: ov.firstElementChild, close };
}

// Диалог подтверждения: resolve(true) при согласии.
export function confirmDialog({ title, text, ok = 'Подтвердить', danger = false }) {
  return new Promise(resolve => {
    const m = openModal(`<h2>${esc(title)}</h2><p>${esc(text)}</p>
      <div class="row end mt"><button class="btn" data-r="0">Отмена</button>
      <button class="btn ${danger ? 'danger' : 'olive'}" data-r="1">${esc(ok)}</button></div>`);
    m.el.querySelectorAll('[data-r]').forEach(b => b.addEventListener('click', () => { m.close(); resolve(b.dataset.r === '1'); }));
  });
}
