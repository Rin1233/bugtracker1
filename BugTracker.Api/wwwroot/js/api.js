// Все запросы к серверу идут через этот файл.
// Демо-режим без сервера: откройте сайт с ?mock=1 (выключить: ?mock=0).
export class ApiError extends Error {
  constructor(message, status) { super(message); this.status = status; }
}

export const isMock = () => localStorage.getItem('bt.mock') === '1';

function extractMessage(data, status) {
  if (data?.error) return data.error;
  if (data?.errors) {
    const first = Object.values(data.errors).flat()[0];
    if (first) return first;
  }
  if (status === 401) return 'Требуется вход.';
  if (status === 403) return 'Недостаточно прав.';
  if (status === 404) return 'Не найдено.';
  return `Что-то пошло не так (код ${status}).`;
}

async function request(method, url, body) {
  if (isMock()) {
    const { mockRequest } = await import('./mock.js');
    return mockRequest(method, url, body);
  }
  const options = { method, headers: {}, credentials: 'same-origin' };
  if (body instanceof FormData) {
    options.body = body;
  } else if (body !== undefined) {
    options.headers['Content-Type'] = 'application/json';
    options.body = JSON.stringify(body);
  }
  let res;
  try { res = await fetch(url, options); } catch { throw new ApiError('Нет связи с сервером.', 0); }
  const text = await res.text();
  let data = null;
  if (text) { try { data = JSON.parse(text); } catch { data = null; } }
  if (!res.ok) throw new ApiError(extractMessage(data, res.status), res.status);
  return data;
}

export const api = {
  get: url => request('GET', url),
  post: (url, body = {}) => request('POST', url, body),
  put: (url, body = {}) => request('PUT', url, body),
  del: url => request('DELETE', url),
  upload: (url, file) => { const fd = new FormData(); fd.append('file', file); return request('POST', url, fd); },
};
