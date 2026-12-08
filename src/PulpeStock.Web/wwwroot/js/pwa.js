if ('serviceWorker' in navigator && window.isSecureContext) {
    window.addEventListener('load', () => {
        navigator.serviceWorker.register('/service-worker.js').catch(() => {
            // La aplicación en línea sigue funcionando si no se pudo instalar la caché pública.
        });
    });
}
