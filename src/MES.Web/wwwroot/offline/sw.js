// Service worker of the offline terminal: keeps the page and its script so they open without a network.
const CACHE_NAME = 'mes-offline-terminal-v1';
const FILES = ['/offline/terminal.html', '/offline/terminal.js'];

self.addEventListener('install', event => {
    event.waitUntil(caches.open(CACHE_NAME).then(cache => cache.addAll(FILES)));
    self.skipWaiting();
});

self.addEventListener('activate', event => {
    event.waitUntil(caches.keys().then(names => Promise.all(
        names.filter(name => name !== CACHE_NAME).map(name => caches.delete(name)))));
    self.clients.claim();
});

self.addEventListener('fetch', event => {
    const url = new URL(event.request.url);
    // Only the two files of the page are answered from the cache; data requests always go to the network.
    if (event.request.method === 'GET' && FILES.includes(url.pathname)) {
        event.respondWith(fetch(event.request).catch(() => caches.match(event.request)));
    }
});
