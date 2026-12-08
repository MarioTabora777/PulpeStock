const CACHE_PUBLICA = 'pulpestock-publico-v1';
const ARCHIVOS_PUBLICOS = [
    '/sin-conexion.html', '/css/site.css', '/icons/icon-192.png',
    '/icons/icon-512.png', '/icons/maskable-512.png'
];

self.addEventListener('install', evento => {
    evento.waitUntil(caches.open(CACHE_PUBLICA).then(cache => cache.addAll(ARCHIVOS_PUBLICOS)));
});

self.addEventListener('activate', evento => {
    evento.waitUntil(caches.keys().then(claves => Promise.all(
        claves.filter(clave => clave.startsWith('pulpestock-publico-') && clave !== CACHE_PUBLICA)
            .map(clave => caches.delete(clave))
    )).then(() => self.clients.claim()));
});

self.addEventListener('fetch', evento => {
    const solicitud = evento.request;
    const url = new URL(solicitud.url);
    if (solicitud.method !== 'GET' || url.origin !== self.location.origin) return;

    // Solo los recursos públicos explícitos se conservan en el dispositivo.
    if (ARCHIVOS_PUBLICOS.includes(url.pathname)) {
        evento.respondWith(caches.match(url.pathname).then(respuesta => respuesta || fetch(solicitud)));
        return;
    }
    if (solicitud.mode === 'navigate') {
        evento.respondWith(fetch(solicitud).catch(() => caches.match('/sin-conexion.html')));
    }
});
