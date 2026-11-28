(() => {
    'use strict';

    const sinAcentos = (t) => t.normalize('NFD').replace(/\p{M}/gu, '').toLowerCase();

    // ---------- Buscador del historial ----------
    const buscador = document.getElementById('buscar-historial');
    if (buscador) {
        buscador.addEventListener('input', () => {
            const q = sinAcentos(buscador.value.trim());
            document.querySelectorAll('.entrada-hist').forEach((el) => {
                el.hidden = q !== '' && !sinAcentos(el.textContent).includes(q);
            });
        });
    }

    // ---------- Formulario ----------
    const form = document.getElementById('form-entrada');
    if (!form) return;

    const cuerpo = document.getElementById('lineas');
    const plantilla = document.getElementById('plantilla-linea');
    const urlEmoji = form.dataset.emojiUrl;
    const emojiDefecto = form.dataset.emojiDefecto;

    const dinero = new Intl.NumberFormat('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
    const temporizadores = new WeakMap();

    const redondear = (n) => Math.round((n + Number.EPSILON) * 100) / 100;
    const filas = () => cuerpo.querySelectorAll('.linea');
    const preciosIncluyenItbis = () =>
        form.querySelector('input[name="PreciosIncluyenItbis"]:checked')?.value === 'true';

    // ---------- Cálculo (solo vista previa: el servidor recalcula al guardar) ----------
    function calcularFila(fila) {
        const cantidad = parseFloat(fila.querySelector('.linea__cantidad').value) || 0;
        const precio = parseFloat(fila.querySelector('.linea__precio').value) || 0;
        const tasa = parseFloat(fila.querySelector('.linea__impuesto').selectedOptions[0]?.dataset.tasa) || 0;

        const bruto = redondear(cantidad * precio);
        let subtotal, itbis, total;

        if (preciosIncluyenItbis()) {
            total = bruto;
            subtotal = redondear(total / (1 + tasa));
            itbis = redondear(total - subtotal);
        } else {
            subtotal = bruto;
            itbis = redondear(subtotal * tasa);
            total = redondear(subtotal + itbis);
        }

        fila.querySelector('.linea__subtotal').value = dinero.format(subtotal);
        fila.querySelector('.linea__itbis').value = dinero.format(itbis);
        fila.querySelector('.linea__total').value = dinero.format(total);
        return { subtotal, itbis, total };
    }

    function recalcular() {
        let subtotal = 0, itbis = 0, total = 0;
        filas().forEach((fila) => {
            const r = calcularFila(fila);
            subtotal += r.subtotal;
            itbis += r.itbis;
            total += r.total;
        });
        document.getElementById('total-subtotal').value = dinero.format(redondear(subtotal));
        document.getElementById('total-itbis').value = dinero.format(redondear(itbis));
        document.getElementById('total-general').value = dinero.format(redondear(total));
    }

    // ---------- Filas: los nombres Lineas[0], Lineas[1]... deben quedar seguidos ----------
    function reindexar() {
        filas().forEach((fila, i) => {
            fila.querySelectorAll('[name^="Lineas["]').forEach((campo) => {
                campo.name = campo.name.replace(/^Lineas\[[^\]]*\]/, 'Lineas[' + i + ']');
            });
        });
    }

    function agregarLinea() {
        const html = plantilla.innerHTML.replaceAll('__i__', String(filas().length));
        cuerpo.insertAdjacentHTML('beforeend', html);
        reindexar();
        recalcular();
        cuerpo.lastElementChild.querySelector('.linea__nombre')?.focus();
    }

    function quitarLinea(fila) {
        if (filas().length > 1) {
            fila.remove();
        } else {
            // Última fila: no se borra, se limpia.
            fila.querySelectorAll('input[type="text"], input[type="number"]').forEach((c) => { c.value = ''; });
            const emoji = fila.querySelector('.linea__emoji');
            delete emoji.dataset.manual;
            emoji.value = emojiDefecto;
        }
        reindexar();
        recalcular();
    }

    // ---------- Emoji: se busca solo al escribir el nombre (el servidor consulta internet) ----------
    function sugerirEmoji(fila, nombre) {
        const campo = fila.querySelector('.linea__emoji');
        if (campo.dataset.manual === '1') return; // si lo cambiaste tú, se respeta

        clearTimeout(temporizadores.get(fila));
        nombre = nombre.trim();
        if (nombre.length < 3) return;

        temporizadores.set(fila, setTimeout(async () => {
            try {
                const resp = await fetch(urlEmoji + '?nombre=' + encodeURIComponent(nombre), {
                    headers: { Accept: 'application/json' },
                    credentials: 'same-origin'
                });
                if (!resp.ok) return;
                const { emoji } = await resp.json();
                if (emoji && campo.dataset.manual !== '1') campo.value = emoji;
            } catch {
                /* sin conexión: se queda el icono actual */
            }
        }, 700));
    }

    // Al editar una entrada, los iconos que ya tenía no se cambian solos.
    if (form.dataset.editando === '1') {
        cuerpo.querySelectorAll('.linea__emoji').forEach((c) => { c.dataset.manual = '1'; });
    }

    // ---------- Eventos ----------
    cuerpo.addEventListener('input', (e) => {
        const fila = e.target.closest('.linea');
        if (!fila) return;
        if (e.target.matches('.linea__cantidad, .linea__precio')) recalcular();
        if (e.target.matches('.linea__nombre')) sugerirEmoji(fila, e.target.value);
        if (e.target.matches('.linea__emoji')) {
            // Si lo dejas vacío, vuelve a ser automático; si escribes uno, se respeta.
            if (e.target.value.trim() === '') delete e.target.dataset.manual;
            else e.target.dataset.manual = '1';
        }
    });

    form.addEventListener('change', (e) => {
        if (e.target.matches('.linea__impuesto') || e.target.name === 'PreciosIncluyenItbis') recalcular();
    });

    cuerpo.addEventListener('click', (e) => {
        const boton = e.target.closest('.btn--quitar');
        if (boton) quitarLinea(boton.closest('.linea'));
    });

    document.getElementById('agregar-linea').addEventListener('click', agregarLinea);

    form.addEventListener('submit', () => {
        reindexar();
        form.querySelector('button[type="submit"]').disabled = true; // evita doble envío
    });

    reindexar();
    recalcular();
})();
