(() => {
    'use strict';

    // Abre automáticamente el modal correspondiente si el servidor lo indicó
    document.querySelectorAll('dialog.modal-flotante[data-abrir="1"]').forEach((dialogo) => {
        if (typeof dialogo.showModal === 'function') {
            dialogo.showModal();
        }
    });

    // Abrir sub-ventana flotante desde cualquier botón con data-modal-target
    document.addEventListener('click', (e) => {
        const disparador = e.target.closest('[data-modal-target]');
        if (disparador) {
            const objetivo = document.getElementById(disparador.dataset.modalTarget);
            if (objetivo && typeof objetivo.showModal === 'function') {
                objetivo.showModal();
            }
            return;
        }

        // Cerrar con botón ✕
        const botonCerrar = e.target.closest('[data-modal-cerrar]');
        if (botonCerrar) {
            botonCerrar.closest('dialog')?.close();
            return;
        }

        // Cerrar al hacer clic fuera de la caja del modal
        if (e.target.matches('dialog.modal-flotante')) {
            e.target.close();
        }
    });
})();