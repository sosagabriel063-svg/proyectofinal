(function () {
    const hexRegex = /^#[0-9a-fA-F]{6}$/;

    function aplicarColores(primario, fondo) {
        if (primario && hexRegex.test(primario)) {
            document.documentElement.style.setProperty("--vino-vivo", primario);
            document.documentElement.style.setProperty("--color-primario", primario);
            document.querySelectorAll(".mascot-accent, #antenna-light").forEach((el) => {
                el.setAttribute("fill", primario);
            });
        }
        if (fondo && hexRegex.test(fondo)) {
            document.documentElement.style.setProperty("--vino", fondo);
            document.documentElement.style.setProperty("--vino-oscuro", fondo);
            document.documentElement.style.setProperty("--color-fondo", fondo);
        }
    }

    const temaEl = document.getElementById("tema-datos");
    if (temaEl) {
        aplicarColores(temaEl.dataset.primario, temaEl.dataset.fondo);
    }

    const btnAbrir = document.getElementById("btn-abrir-pers");
    const btnCerrar = document.getElementById("btn-cerrar-pers");
    const modal = document.getElementById("modal-pers");
    const inpPrimario = document.getElementById("inp-color-primario");
    const inpFondo = document.getElementById("inp-color-fondo");

    if (!btnAbrir || !modal) return;

    btnAbrir.addEventListener("click", () => {
        modal.classList.add("abierto");
        modal.style.display = "flex";
    });

    function cerrarModal() {
        modal.classList.remove("abierto");
        modal.style.display = "none";
    }

    if (btnCerrar) btnCerrar.addEventListener("click", cerrarModal);

    modal.addEventListener("click", (e) => {
        if (e.target === modal) cerrarModal();
    });

    if (inpPrimario) {
        inpPrimario.addEventListener("input", () => {
            aplicarColores(inpPrimario.value, null);
        });
    }

    if (inpFondo) {
        inpFondo.addEventListener("input", () => {
            aplicarColores(null, inpFondo.value);
        });
    }
})();