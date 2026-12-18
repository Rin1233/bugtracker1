import { api } from './api.js';
import { state } from './state.js';
import { route, start } from './router.js';
import { renderHeader } from './components/header.js';
import { renderLogin } from './pages/login.js';
import { renderProjects } from './pages/projects.js';
import { renderNewProject } from './pages/new-project.js';
import { renderJoin } from './pages/join.js';
import { renderMembers } from './pages/members.js';
import { renderTickets } from './pages/tickets.js';
import { renderNewTicket } from './pages/new-ticket.js';
import { renderTicket } from './pages/ticket.js';
import { renderSoftware } from './pages/software.js';
import { renderUpdates } from './pages/updates.js';
import { renderProfile } from './pages/profile.js';

// ?mock=1 включает демо-режим без сервера, ?mock=0 выключает его.
const params = new URLSearchParams(location.search);
if (params.has('mock')) {
  localStorage.setItem('bt.mock', params.get('mock') === '0' ? '0' : '1');
  history.replaceState(null, '', location.pathname + location.hash);
}

route('login', renderLogin, { isPublic: true });
route('projects', renderProjects);
route('new-project', renderNewProject);
route('join', renderJoin);
route('members', renderMembers);
route('tickets', renderTickets);
route('new-ticket', renderNewTicket);
route('ticket', renderTicket);
route('software', renderSoftware);
route('updates', renderUpdates);
route('profile', renderProfile);

try { state.user = await api.get('/api/me'); } catch { state.user = null; }
renderHeader();
start();
