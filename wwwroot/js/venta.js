(() => {
    'use strict';

    const form = document.getElementById('form-venta');
    if (!form) return;

    const entrada = document.getElementById('buscar-producto');
    const lista = document.getElementById('resultados');
    const carrito = document.getElementById('carrito');
    const filaVacia = document.getElementById('carrito-vacio');
    const cajaErrores = document.getElementById('errores-venta');
    const formaPago = document.getElementById('FormaPago');
    const efectivo = document.getElementById('EfectivoRecibido');
    const campoEfectivo = document.getElementById('campo-efectivo');
    const filaCambio = document.getElementById('fila-cambio');
    const botonCobrar = document.getElementById('boton-cobrar');
    const urlBuscar = form.dataset.buscarUrl;

    const dinero = new Intl.NumberFormat('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
    const cantidadTexto = (n) => Number(n).toLocaleString('en-US', { maximumFractionDigits: 3 });
    const redondear = (n) => Math.round((n + Number.EPSILON) * 100) / 100;
    const filas = () => carrito.querySelectorAll('tr.item');
    const obtenerNombre = (p) => p.nombre ?? p.articulo ?? p.descripcion ?? p.Nombre ?? p.Articulo ?? '';

    let temporizador = null;
    let resultados = [];
    let turnoBusqueda = 0;
    let totalVenta = 0;

    function el(etiqueta, clase, texto) {
        const nodo = document.createElement(etiqueta);
        if (clase) nodo.className = clase;
        if (texto !== undefined) nodo.textContent = texto;
        return nodo;
    }

    // ---------- Cálculo ----------
    function calcular(cantidad, precio, tasa, incluyeItbis) {
        const bruto = redondear(cantidad * precio);
        if (incluyeItbis) {
            const sub = redondear(bruto / (1 + tasa));
            return { sub, itbis: redondear(bruto - sub), total: bruto };
        }
        const itbis = redondear(bruto * tasa);
        return { sub: bruto, itbis, total: redondear(bruto + itbis) };
    }

    function recalcular() {
        let sub = 0, itbis = 0, total = 0;

        filas().forEach((fila) => {
            const cantidad = parseFloat(fila.querySelector('.item__cantidad').value) || 0;
            const r = calcular(cantidad, parseFloat(fila.dataset.precio), parseFloat(fila.dataset.tasa), fila.dataset.incluye === '1');
            fila.querySelector('.item__itbis').value = dinero.format(r.itbis);
            fila.querySelector('.item__valor').value = dinero.format(r.sub);
            sub += r.sub;
            itbis += r.itbis;
            total += r.total;
        });

        sub = redondear(sub);
        itbis = redondear(itbis);
        total = redondear(total);
        totalVenta = total;

        document.getElementById('venta-subtotal').value = dinero.format(sub);
        document.getElementById('venta-itbis').value = dinero.format(itbis);
        document.getElementById('venta-total').value = dinero.format(total);

        const esEfectivo = formaPago.value === 'Efectivo';
        campoEfectivo.hidden = !esEfectivo;
        filaCambio.hidden = !esEfectivo;
        efectivo.required = esEfectivo;
        efectivo.min = esEfectivo ? String(total) : '0';

        const recibido = parseFloat(efectivo.value) || 0;
        document.getElementById('venta-cambio').value = dinero.format(Math.max(0, redondear(recibido - total)));

        filaVacia.hidden = filas().length > 0;
    }

    // ---------- Carrito ----------
    function reindexar() {
        filas().forEach((fila, i) => {
            fila.querySelector('.item__id').name = 'Lineas[' + i + '].EntradaLineaId';
            fila.querySelector('.item__cantidad').name = 'Lineas[' + i + '].Cantidad';
        });
    }

    function agregar(p) {
        const nombre = obtenerNombre(p);
        let fila = carrito.querySelector('tr.item[data-id="' + Number(p.id) + '"]');

        if (fila) {
            const campo = fila.querySelector('.item__cantidad');
            const actual = parseFloat(campo.value) || 0;
            campo.value = Math.min(parseFloat(fila.dataset.existencia), actual + 1);
        } else {
            fila = el('tr', 'item');
            fila.dataset.id = String(Number(p.id));
            fila.dataset.precio = String(p.precioVenta);
            fila.dataset.tasa = String(p.tasa);
            fila.dataset.incluye = p.incluyeItbis ? '1' : '0';
            fila.dataset.existencia = String(p.existencia);

            const idCampo = el('input', 'item__id');
            idCampo.type = 'hidden';
            idCampo.value = String(Number(p.id));

            const producto = el('td', 'item__producto');
            const detalle = el('span', 'item__detalle');
            detalle.append(el('strong', '', nombre), el('small', '', 'Lote ' + p.lote));
            producto.append(idCampo, el('span', 'item__emoji', p.emoji), detalle);

            const precio = el('td', 'num', 'RD$ ' + dinero.format(p.precioFinal));

            const cantidad = el('input', 'item__cantidad');
            cantidad.type = 'number';
            cantidad.min = '0.001';
            cantidad.max = String(p.existencia);
            cantidad.step = 'any';
            cantidad.value = '1';
            cantidad.inputMode = 'decimal';
            cantidad.setAttribute('aria-label', 'Cantidad de ' + nombre);
            const tdCantidad = el('td', 'num');
            tdCantidad.append(cantidad);

            const itbis = el('output', 'item__itbis', '0.00');
            const tdItbis = el('td', 'num');
            tdItbis.append(itbis);

            const valor = el('output', 'item__valor', '0.00');
            const tdValor = el('td', 'num');
            tdValor.append(valor);

            const quitar = el('button', 'btn btn--mini item__quitar', 'Quitar');
            quitar.type = 'button';
            quitar.setAttribute('aria-label', 'Quitar ' + nombre);
            const tdQuitar = el('td');
            tdQuitar.append(quitar);

            fila.append(producto, precio, tdCantidad, tdItbis, tdValor, tdQuitar);
            carrito.append(fila);
        }

        reindexar();
        recalcular();
        cerrarResultados();
        entrada.value = '';
        entrada.focus();
    }

    // ---------- Búsqueda ----------
    function cerrarResultados() {
        lista.hidden = true;
        lista.replaceChildren();
        resultados = [];
    }

    function pintarResultados() {
        lista.replaceChildren();

        if (resultados.length === 0) {
            lista.append(el('li', 'resultados__vacio', 'No se encontró ningún producto.'));
        }

        resultados.forEach((p) => {
            const nombre = obtenerNombre(p);
            const agotado = p.existencia <= 0;
            const sinPrecio = p.precioVenta <= 0;

            const boton = el('button', 'resultado');
            boton.type = 'button';
            boton.disabled = agotado || sinPrecio;
            boton.append(
                el('span', 'resultado__emoji', p.emoji),
                el('span', 'resultado__nombre', nombre),
                el('span', 'resultado__lote', 'Lote ' + p.lote),
                el('span', 'resultado__existencia', agotado ? 'Agotado' : 'Existencia: ' + cantidadTexto(p.existencia)),
                el('span', 'resultado__precio', sinPrecio ? 'Sin precio' : 'RD$ ' + dinero.format(p.precioFinal))
            );
            boton.addEventListener('click', () => agregar(p));

            const item = el('li');
            item.append(boton);
            lista.append(item);
        });

        lista.hidden = false;
    }

    async function buscar(texto) {
        const turno = ++turnoBusqueda;
        try {
            const resp = await fetch(urlBuscar + '?q=' + encodeURIComponent(texto), {
                headers: { Accept: 'application/json' },
                credentials: 'same-origin'
            });
            if (!resp.ok) return;
            const datos = await resp.json();
            if (turno !== turnoBusqueda) return;
            resultados = datos;
            pintarResultados();
        } catch {
            /* sin conexión */
        }
    }

    entrada.addEventListener('input', () => {
        clearTimeout(temporizador);
        const texto = entrada.value.trim();
        if (texto === '') {
            turnoBusqueda++;
            cerrarResultados();
            return;
        }
        temporizador = setTimeout(() => buscar(texto), 250);
    });

    entrada.addEventListener('keydown', (e) => {
        if (e.key === 'Escape') {
            cerrarResultados();
            return;
        }
        if (e.key !== 'Enter') return;

        e.preventDefault();
        const disponibles = resultados.filter((p) => p.existencia > 0 && p.precioVenta > 0);
        const texto = entrada.value.trim().toLowerCase();
        const exacto = disponibles.find((p) => p.lote.toLowerCase() === texto);

        if (exacto) agregar(exacto);
        else if (disponibles.length === 1) agregar(disponibles[0]);
        else if (disponibles.length > 1) lista.querySelector('button:not(:disabled)')?.focus();
    });

    document.addEventListener('click', (e) => {
        if (!e.target.closest('.buscador')) lista.hidden = true;
    });

    // ---------- Eventos del carrito y del pago ----------
    carrito.addEventListener('input', (e) => {
        if (!e.target.matches('.item__cantidad')) return;
        const fila = e.target.closest('tr.item');
        const maximo = parseFloat(fila.dataset.existencia);
        if (parseFloat(e.target.value) > maximo) e.target.value = String(maximo);
        recalcular();
    });

    carrito.addEventListener('click', (e) => {
        const boton = e.target.closest('.item__quitar');
        if (!boton) return;
        boton.closest('tr.item').remove();
        reindexar();
        recalcular();
    });

    formaPago.addEventListener('change', recalcular);
    efectivo.addEventListener('input', recalcular);

    // ---------- Cobrar ----------
    function mostrarErrores(lista_) {
        cajaErrores.replaceChildren();
        const ul = el('ul', 'lista-errores');
        lista_.forEach((t) => ul.append(el('li', '', t)));
        cajaErrores.append(ul);
        cajaErrores.hidden = false;
        cajaErrores.scrollIntoView({ block: 'nearest' });
    }

    form.addEventListener('submit', async (e) => {
        e.preventDefault();
        cajaErrores.hidden = true;

        if (filas().length === 0) {
            mostrarErrores(['Agrega al menos un producto a la factura.']);
            return;
        }

        if (formaPago.value === 'Efectivo') {
            const recibido = parseFloat(efectivo.value);
            if (isNaN(recibido) || redondear(recibido) < totalVenta) {
                mostrarErrores(['El efectivo recibido no puede ser menor al total a pagar.']);
                efectivo.focus();
                return;
            }
        }

        reindexar();
        botonCobrar.disabled = true;

        try {
            const resp = await fetch(form.action, {
                method: 'POST',
                body: new FormData(form),
                credentials: 'same-origin',
                headers: { Accept: 'application/json' }
            });

            let datos = null;
            try { datos = await resp.json(); } catch { /* respuesta sin JSON */ }

            if (resp.ok && datos && datos.ticketUrl) {
                window.location.href = datos.ticketUrl;
                return;
            }
            mostrarErrores(datos && datos.errores && datos.errores.length
                ? datos.errores
                : ['No se pudo guardar la factura. Recarga la página e inténtalo de nuevo.']);
        } catch {
            mostrarErrores(['No hay conexión con el servidor.']);
        }

        botonCobrar.disabled = false;
    });

    recalcular();
})();