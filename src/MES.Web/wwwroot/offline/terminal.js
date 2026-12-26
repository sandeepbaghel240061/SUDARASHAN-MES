// Offline terminal: keeps a copy of the dispatch list, queues operator actions on this device and replays them
// to the portal when the connection is back. Every action has its own id, so a replay can never post twice.
(function () {
    'use strict';
    const HEADERS = { 'X-Mes-Offline': '1' };
    const KEY_QUEUE = 'mes.offline.queue';
    const KEY_LOG = 'mes.offline.log';
    const KEY_JOBS = 'mes.offline.jobs';
    const KEY_WORKCENTERS = 'mes.offline.workcenters';
    const state = document.getElementById('state');
    const queueCount = document.getElementById('queueCount');
    const jobsElement = document.getElementById('jobs');
    const logElement = document.getElementById('log');
    const workCenterSelect = document.getElementById('workCenter');

    const read = (key, fallback) => { try { return JSON.parse(localStorage.getItem(key)) ?? fallback; } catch { return fallback; } };
    const write = (key, value) => localStorage.setItem(key, JSON.stringify(value));
    const newId = () => (crypto.randomUUID ? crypto.randomUUID() : 'xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx'.replace(/[xy]/g, c => { const r = Math.random() * 16 | 0; return (c === 'x' ? r : (r & 3 | 8)).toString(16); }));
    const text = value => String(value ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));

    function setOnline(online) {
        state.textContent = online ? 'Online' : 'Offline';
        state.className = 'badge ' + (online ? 'online' : 'offline');
    }

    async function api(path, options) {
        const response = await fetch(path, Object.assign({ headers: Object.assign({}, HEADERS, options && options.headers), credentials: 'same-origin' }, options));
        if (response.status === 401 || response.status === 302) { throw new Error('Sign in to the portal first.'); }
        if (!response.ok) { throw new Error('The server answered ' + response.status); }
        return response.json();
    }

    async function loadWorkCenters() {
        try {
            const workCenters = await api('/offline/api/work-centers');
            write(KEY_WORKCENTERS, workCenters);
            setOnline(true);
        } catch (error) { setOnline(false); }
        const list = read(KEY_WORKCENTERS, []);
        const selected = workCenterSelect.value;
        workCenterSelect.innerHTML = list.map(item => '<option value="' + text(item.id) + '">' + text(item.code) + ' ' + text(item.name) + '</option>').join('');
        if (selected) { workCenterSelect.value = selected; }
    }

    async function loadJobs() {
        const workCenterId = workCenterSelect.value;
        if (!workCenterId) { return; }
        try {
            const jobs = await api('/offline/api/dispatch/' + encodeURIComponent(workCenterId));
            const all = read(KEY_JOBS, {});
            all[workCenterId] = jobs;
            write(KEY_JOBS, all);
            setOnline(true);
        } catch (error) { setOnline(false); }
        renderJobs();
    }

    function renderJobs() {
        const jobs = (read(KEY_JOBS, {})[workCenterSelect.value]) || [];
        if (jobs.length === 0) { jobsElement.innerHTML = '<p class="muted">No saved jobs for this work center. Connect once and press Refresh list.</p>'; return; }
        jobsElement.innerHTML = jobs.map(job =>
            '<div class="job" data-operation="' + text(job.operationId) + '">' +
            '<h3>' + text(job.orderNumber) + ' / ' + text(job.operationNumber) + ' ' + text(job.operationName) + '</h3>' +
            '<div class="muted">' + text(job.productCode) + ' ' + text(job.productName) + ' - ' + text(job.status) + ' - good ' + text(job.goodQuantity) + ' of ' + text(job.orderQuantity) + ' ' + text(job.uomCode) +
            (job.documentCode ? ' - SOP ' + text(job.documentCode) : '') + '</div>' +
            '<div><button data-kind="Start">Start</button><button data-kind="Pause">Pause</button><button data-kind="Resume">Resume</button>' +
            '<input type="number" min="0" step="any" placeholder="good" size="6" class="good" style="width:90px" />' +
            '<input type="number" min="0" step="any" placeholder="scrap" class="scrap" style="width:90px" />' +
            '<button data-kind="Confirm">Report</button><button data-kind="Complete" class="secondary">Complete</button></div></div>').join('');
    }

    function renderLog() {
        const queue = read(KEY_QUEUE, []);
        const log = read(KEY_LOG, []);
        queueCount.textContent = queue.length + ' waiting';
        const rows = queue.map(item => ({ time: item.occurredAtUtc, kind: item.kind, operation: item.operationId, result: 'Waiting' }))
            .concat(log.slice(-30).reverse());
        logElement.innerHTML = rows.map(row => '<tr><td>' + text(new Date(row.time).toLocaleString()) + '</td><td>' + text(row.kind) + '</td><td>' + text(String(row.operation).slice(0, 8)) + '</td><td class="' + text(row.result) + '">' + text(row.result) + (row.message ? ': ' + text(row.message) : '') + '</td></tr>').join('');
    }

    function enqueue(kind, operationId, extra) {
        const queue = read(KEY_QUEUE, []);
        queue.push(Object.assign({ clientActionId: newId(), kind: kind, operationId: operationId, occurredAtUtc: new Date().toISOString() }, extra || {}));
        write(KEY_QUEUE, queue);
        renderLog();
        sync();
    }

    let syncing = false;
    async function sync() {
        if (syncing) { return; }
        const queue = read(KEY_QUEUE, []);
        if (queue.length === 0) { return; }
        syncing = true;
        try {
            const results = await api('/offline/api/sync', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ actions: queue }) });
            const log = read(KEY_LOG, []);
            const done = new Set();
            results.forEach(result => {
                const item = queue.find(candidate => candidate.clientActionId === result.clientActionId);
                done.add(result.clientActionId);
                log.push({ time: item ? item.occurredAtUtc : new Date().toISOString(), kind: item ? item.kind : '', operation: item ? item.operationId : '', result: result.status, message: result.message });
            });
            write(KEY_LOG, log.slice(-200));
            write(KEY_QUEUE, queue.filter(item => !done.has(item.clientActionId)));
            setOnline(true);
            await loadJobs();
        } catch (error) {
            setOnline(false);
        } finally {
            syncing = false;
            renderLog();
        }
    }

    jobsElement.addEventListener('click', event => {
        const button = event.target.closest('button[data-kind]');
        if (!button) { return; }
        const card = button.closest('.job');
        const operationId = card.dataset.operation;
        const extra = {};
        if (button.dataset.kind === 'Confirm') {
            extra.goodQuantity = Number(card.querySelector('.good').value || 0);
            extra.scrapQuantity = Number(card.querySelector('.scrap').value || 0);
            if (extra.goodQuantity <= 0 && extra.scrapQuantity <= 0) { alert('Type a good or scrap quantity first.'); return; }
        }
        enqueue(button.dataset.kind, operationId, extra);
    });
    document.getElementById('syncButton').addEventListener('click', sync);
    document.getElementById('refreshButton').addEventListener('click', loadJobs);
    workCenterSelect.addEventListener('change', () => { loadJobs(); });
    window.addEventListener('online', () => { sync(); loadJobs(); });
    window.addEventListener('offline', () => setOnline(false));

    if ('serviceWorker' in navigator) { navigator.serviceWorker.register('/offline/sw.js', { scope: '/offline/' }).catch(() => { }); }
    setOnline(navigator.onLine);
    loadWorkCenters().then(loadJobs).then(sync);
    setInterval(sync, 30000);
    renderJobs();
    renderLog();
})();
