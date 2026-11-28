(() => {
    const btnImprimir = document.getElementById("btnImprimirPaquete");
    if (btnImprimir) {
        btnImprimir.addEventListener("click", () => window.print());
    }

    const contenedor = document.getElementById("estDatosSerie");
    if (!contenedor) return;

    let serie = [];
    try {
        serie = JSON.parse(contenedor.dataset.serie || "[]");
    } catch {
        serie = [];
    }

    dibujarBarras("canvasBarras", serie);
    dibujarLinea("canvasLinea", serie);
    dibujarDona("canvasDona", serie);
})();

function prepararCanvas(canvas) {
    const dpr = window.devicePixelRatio || 1;
    const rect = canvas.getBoundingClientRect();
    const ancho = Math.max(260, rect.width || 340);
    const alto = canvas.height || 200;
    canvas.width = ancho * dpr;
    canvas.height = alto * dpr;
    const ctx = canvas.getContext("2d");
    ctx.scale(dpr, dpr);
    return { ctx, ancho, alto };
}

function dibujarBarras(id, datos) {
    const canvas = document.getElementById(id);
    if (!canvas) return;
    const { ctx, ancho, alto } = prepararCanvas(canvas);
    ctx.clearRect(0, 0, ancho, alto);

    if (!datos.length) {
        ctx.fillStyle = "#b5bac4";
        ctx.font = "13px sans-serif";
        ctx.fillText("Sin movimientos en este rango.", 12, 30);
        return;
    }

    const maxVal = Math.max(1, ...datos.flatMap(d => [Number(d.Ventas || 0), Number(d.Reembolsos || 0)]));
    const padL = 10, padR = 10, padT = 16, padB = 28;
    const utilW = ancho - padL - padR;
    const utilH = alto - padT - padB;
    const paso = utilW / datos.length;
    const anchoBarra = Math.max(6, Math.min(20, paso * 0.34));

    datos.forEach((d, i) => {
        const xBase = padL + i * paso + paso * 0.15;
        const v = Number(d.Ventas || 0);
        const r = Number(d.Reembolsos || 0);

        const hV = (v / maxVal) * utilH;
        ctx.fillStyle = "#266948";
        ctx.fillRect(xBase, padT + utilH - hV, anchoBarra, hV);

        const hR = (r / maxVal) * utilH;
        ctx.fillStyle = "#9e2334";
        ctx.fillRect(xBase + anchoBarra + 3, padT + utilH - hR, anchoBarra, hR);

        if (datos.length <= 15 || i % Math.ceil(datos.length / 8) === 0) {
            ctx.fillStyle = "#b5bac4";
            ctx.font = "10px sans-serif";
            ctx.fillText(d.Fecha, xBase, alto - 8);
        }
    });
}

function dibujarLinea(id, datos) {
    const canvas = document.getElementById(id);
    if (!canvas) return;
    const { ctx, ancho, alto } = prepararCanvas(canvas);
    ctx.clearRect(0, 0, ancho, alto);

    if (!datos.length) return;

    const valores = datos.map(d => Number(d.Neta || 0));
    const maxV = Math.max(1, ...valores);
    const minV = Math.min(0, ...valores);
    const rango = Math.max(1, maxV - minV);
    const pad = 22;
    const utilW = ancho - pad * 2;
    const utilH = alto - pad * 2;

    ctx.beginPath();
    ctx.strokeStyle = "#d96b90";
    ctx.lineWidth = 2.5;

    datos.forEach((d, i) => {
        const x = pad + (datos.length === 1 ? utilW / 2 : (i / (datos.length - 1)) * utilW);
        const y = pad + utilH - ((Number(d.Neta || 0) - minV) / rango) * utilH;
        if (i === 0) ctx.moveTo(x, y);
        else ctx.lineTo(x, y);
    });
    ctx.stroke();

    datos.forEach((d, i) => {
        const x = pad + (datos.length === 1 ? utilW / 2 : (i / (datos.length - 1)) * utilW);
        const y = pad + utilH - ((Number(d.Neta || 0) - minV) / rango) * utilH;
        ctx.beginPath();
        ctx.arc(x, y, 3.5, 0, Math.PI * 2);
        ctx.fillStyle = "#ffffff";
        ctx.fill();
    });
}

function dibujarDona(id, datos) {
    const canvas = document.getElementById(id);
    if (!canvas) return;
    const { ctx, ancho, alto } = prepararCanvas(canvas);
    ctx.clearRect(0, 0, ancho, alto);

    const positivos = datos.filter(d => Number(d.Neta || 0) > 0);
    const total = positivos.reduce((acc, d) => acc + Number(d.Neta || 0), 0);
    if (total <= 0) return;

    const colores = ["#5c162e", "#266948", "#8f2d56", "#3a7d5c", "#a84263", "#2b547e"];
    const cx = ancho / 2;
    const cy = alto / 2;
    const radioExt = Math.min(cx, cy) - 12;
    const radioInt = radioExt * 0.56;

    let anguloActual = -Math.PI / 2;
    positivos.forEach((d, idx) => {
        const porcion = (Number(d.Neta || 0) / total) * Math.PI * 2;
        ctx.beginPath();
        ctx.moveTo(cx, cy);
        ctx.arc(cx, cy, radioExt, anguloActual, anguloActual + porcion);
        ctx.closePath();
        ctx.fillStyle = colores[idx % colores.length];
        ctx.fill();
        anguloActual += porcion;
    });

    ctx.beginPath();
    ctx.arc(cx, cy, radioInt, 0, Math.PI * 2);
    ctx.fillStyle = "#262930";
    ctx.fill();
}