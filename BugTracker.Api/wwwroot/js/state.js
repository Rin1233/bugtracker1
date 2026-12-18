import { api } from './api.js';

// Единое хранилище состояния. Выбранный проект запоминается между перезагрузками.
export const state = {
  user: null,                                   // { id, email, name }
  projects: [],                                 // [{ id, name, role }]
  projectId: localStorage.getItem('bt.project'),
  ticketFilter: {},                             // фильтры списка тикетов
};

export function setProject(id) {
  state.projectId = id;
  if (id) localStorage.setItem('bt.project', id); else localStorage.removeItem('bt.project');
}

export const currentProject = () => state.projects.find(p => p.id === state.projectId) ?? null;

export async function loadProjects() {
  state.projects = await api.get('/api/projects');
  if (!currentProject()) setProject(state.projects[0]?.id ?? null);
  return state.projects;
}
