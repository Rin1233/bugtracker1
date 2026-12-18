import { api } from '../api.js';
import { state, setProject } from '../state.js';
import { esc } from '../utils.js';
import { fmtSize } from '../ui.js';

const MAX_FILES = 5, MAX_BYTES = 10 * 1024 * 1024;

export function renderNewTicket(root) {
  const testerProjects = state.projects.filter(p => p.role === 'Tester');
  if (!testerProjects.length) {
    root.innerHTML = `<div class="card empty"><h2>Создавать тикеты могут тестировщики</h2>
      <p class="hint">В ваших проектах у вас нет роли тестировщика.</p><a class="btn olive" href="#tickets">К списку тикетов</a></div>`;
    return;
  }
  const files = [];
  const cur = testerProjects.find(p => p.id === state.projectId)?.id ?? testerProjects[0].id;

  root.innerHTML = `<div class="pagehead"><a class="btn olive" href="#tickets">‹ Назад</a><h1>Новый тикет</h1></div>
    <form id="f" novalidate><div class="card">
      <label for="p">Проект</label><select id="p">${testerProjects.map(p => `<option value="${esc(p.id)}" ${p.id === cur ? 'selected' : ''}>${esc(p.name)}</option>`).join('')}</select>
      <label for="t">Заголовок</label><input id="t" placeholder="Коротко: что сломано" maxlength="200">
      <label for="d">Описание</label><textarea id="d" placeholder="Шаги воспроизведения, ожидаемый и фактический результат, рекомендации по приоритету и срокам"></textarea>
      <div class="row" style="margin-top:14px"><span>Вложения</span><button type="button" class="btn olive" id="att">Прикрепить файл</button>
        <input type="file" id="file" multiple hidden><span id="chips"></span></div>
      <p class="hint">До ${MAX_FILES} файлов, каждый до ${fmtSize(MAX_BYTES)}.</p>
      <div class="err" id="err" hidden></div></div>
      <div class="mt"><button class="btn olive" id="ok">Создать тикет</button></div></form>`;

  const err = root.querySelector('#err'), chips = root.querySelector('#chips'), fileInput = root.querySelector('#file');
  const showErr = msg => { err.textContent = msg; err.hidden = !msg; };
  function drawChips() {
    chips.innerHTML = files.map((f, i) => `<span class="chip">${esc(f.name)} (${fmtSize(f.size)})<button type="button" class="x" data-i="${i}" aria-label="Убрать файл">x</button></span>`).join('');
    chips.querySelectorAll('.x').forEach(b => b.addEventListener('click', () => { files.splice(Number(b.dataset.i), 1); drawChips(); }));
  }
  root.querySelector('#att').addEventListener('click', () => fileInput.click());
  fileInput.addEventListener('change', () => {
    showErr('');
    for (const f of fileInput.files) {
      if (f.size > MAX_BYTES) { showErr(`Файл «${f.name}» слишком большой. Загрузите файл до ${fmtSize(MAX_BYTES)}.`); continue; }
      if (files.length >= MAX_FILES) { showErr(`Можно прикрепить не больше ${MAX_FILES} файлов.`); break; }
      files.push(f);
    }
    fileInput.value = ''; drawChips();
  });

  root.querySelector('#f').addEventListener('submit', async e => {
    e.preventDefault();
    const title = root.querySelector('#t').value.trim(), description = root.querySelector('#d').value.trim();
    if (!title) { showErr('Заполните заголовок: без него тикет не сохранить.'); return; }
    const ok = root.querySelector('#ok'); ok.disabled = true; showErr('');
    try {
      const projectId = root.querySelector('#p').value;
      const t = await api.post(`/api/projects/${projectId}/tickets`, { title, description });
      setProject(projectId);
      const failed = [];
      for (const f of files) { try { await api.upload(`/api/tickets/${t.id}/attachments`, f); } catch { failed.push(f.name); } }
      if (failed.length) {
        showErr(`Тикет создан, но не удалось загрузить: ${failed.join(', ')}. Добавьте файлы позже.`);
        err.insertAdjacentHTML('beforeend', ` <a class="ul" href="#ticket/${esc(t.id)}">Открыть тикет</a>`);
        return;
      }
      location.hash = '#tickets';
    } catch (ex) { showErr(ex.message); ok.disabled = false; }
  });
}
