const spotlight = document.getElementById('spotlight');
const pupilL = document.getElementById('pupil-l');
const pupilR = document.getElementById('pupil-r');
const mascot = document.getElementById('mascot');
const speech = document.getElementById('speech');
const antennaLight = document.getElementById('antenna-light');

/* 1. Mirada del personaje + luz de fondo */
window.addEventListener('mousemove', e => {
    if (spotlight) {
        spotlight.style.setProperty('--sx', `${e.clientX}px`);
        spotlight.style.setProperty('--sy', `${e.clientY}px`);
    }

    if (mascot && pupilL && pupilR) {
        const rect = mascot.getBoundingClientRect();
        const faceX = rect.left + rect.width / 2;
        const faceY = rect.top + 55;

        const angle = Math.atan2(e.clientY - faceY, e.clientX - faceX);
        const dist = Math.min(3.5, Math.hypot(e.clientX - faceX, e.clientY - faceY) / 45);

        pupilL.setAttribute('cx', 60 + Math.cos(angle) * dist);
        pupilL.setAttribute('cy', 52 + Math.sin(angle) * dist);
        pupilR.setAttribute('cx', 90 + Math.cos(angle) * dist);
        pupilR.setAttribute('cy', 52 + Math.sin(angle) * dist);
    }
});

/* 2. Efecto 3D en módulos + reacción del personaje */
document.querySelectorAll('.module').forEach(card => {
    card.addEventListener('mousemove', e => {
        const rect = card.getBoundingClientRect();
        const x = e.clientX - rect.left;
        const y = e.clientY - rect.top;

        const rotateX = ((y - rect.height / 2) / (rect.height / 2)) * -13;
        const rotateY = ((x - rect.width / 2) / (rect.width / 2)) * 13;

        card.style.setProperty('--mx', `${x}px`);
        card.style.setProperty('--my', `${y}px`);
        card.style.transform = `rotateX(${rotateX}deg) rotateY(${rotateY}deg) scale(1.045)`;
        card.style.boxShadow = `${-rotateY * 1.8}px ${rotateX * 1.8 + 16}px 36px rgba(0,0,0,0.45)`;
    });

    card.addEventListener('mouseenter', () => {
        if (speech) {
            speech.textContent = card.dataset.msg;
            speech.style.borderColor = card.dataset.color;
        }
        if (antennaLight) antennaLight.setAttribute('fill', card.dataset.color);
    });

    card.addEventListener('mouseleave', () => {
        card.style.transform = 'rotateX(0deg) rotateY(0deg) scale(1)';
        card.style.boxShadow = '';
        if (speech) {
            speech.textContent = '¡Hola! ¿Qué módulo abrimos?';
            speech.style.borderColor = '#1c1c1e';
        }
        if (antennaLight) antennaLight.setAttribute('fill', '#ad405b');
    });
});

/* 3. Salto al hacer clic en el personaje */
   const frases = [
    '¡Inventario al 100%! 🚀',
    '¡Todo cuadra perfecto! ✅',
    '¿Registramos una venta? 🛒',
    '¡Stock bajo control! 📦',
    '¡Hoy se vende duro! 💸',
    '¡Ni un producto perdido! 🔍',
    '¡Caja lista para facturar! 🧾',
    '¡Almacén impecable! ✨',
    '¡Las ganancias van subiendo! 📈',
    '¡Cero fallos en el conteo! 🎯',
    '¡A darle con todo hoy! 💪',
    '¡Mercancía nueva lista para entrar! 📥',
    '¡Todo en orden por aquí! 😎',
    '¿Revisaste las estadísticas de hoy? 📊',
    '¡Un cliente satisfecho más! 🤝',
    '¡Control total del negocio! 🧠',
    '¡Que no falte nada en almacén! 📋',
    '¡Sistema rápido y sin errores! 💻',
    '¡Listo para cerrar el día con éxito! 🏆',
    '¡Cada peso bien contado! 💰',
    '¡Seguimos creciendo! 🔥',

    '¿Registramos una venta? 🛒',
];

if (mascot) {
    mascot.addEventListener('click', () => {
        mascot.classList.remove('jump');
        void mascot.offsetWidth;
        mascot.classList.add('jump');
        if (speech) speech.textContent = frases[Math.floor(Math.random() * frases.length)];
    });
}

/* 4. Cubos 3D flotando en el fondo */
const canvas = document.getElementById('bg-canvas');
if (canvas) {
    const ctx = canvas.getContext('2d');
    let w, h, items = [];
    const colors = [
        'rgba(255,255,255,0.12)',
        'rgba(173,64,91,0.22)',
        'rgba(52,199,89,0.14)',
        'rgba(10,132,255,0.14)',
        'rgba(255,159,10,0.14)'
    ];

    function resize() {
        w = canvas.width = window.innerWidth;
        h = canvas.height = window.innerHeight;
    }
    window.addEventListener('resize', resize);
    resize();

    class IsoCube {
        constructor(init) { this.reset(init); }
        reset(init = false) {
            this.x = Math.random() * w;
            this.y = init ? Math.random() * h : h + 40;
            this.size = Math.random() * 18 + 10;
            this.vy = Math.random() * 0.6 + 0.25;
            this.vx = (Math.random() - 0.5) * 0.35;
            this.rot = Math.random() * Math.PI * 2;
            this.vrot = (Math.random() - 0.5) * 0.015;
            this.color = colors[Math.floor(Math.random() * colors.length)];
        }
        update() {
            this.y -= this.vy;
            this.x += this.vx;
            this.rot += this.vrot;
            if (this.y < -50) this.reset();
        }
        draw() {
            ctx.save();
            ctx.translate(this.x, this.y);
            ctx.rotate(this.rot);
            ctx.strokeStyle = this.color;
            ctx.lineWidth = 1.6;
            const s = this.size;
            ctx.beginPath();
            ctx.moveTo(0, -s);
            ctx.lineTo(s * 0.86, -s * 0.5);
            ctx.lineTo(s * 0.86, s * 0.5);
            ctx.lineTo(0, s);
            ctx.lineTo(-s * 0.86, s * 0.5);
            ctx.lineTo(-s * 0.86, -s * 0.5);
            ctx.closePath();
            ctx.moveTo(0, 0); ctx.lineTo(0, s);
            ctx.moveTo(0, 0); ctx.lineTo(s * 0.86, -s * 0.5);
            ctx.moveTo(0, 0); ctx.lineTo(-s * 0.86, -s * 0.5);
            ctx.stroke();
            ctx.restore();
        }
    }

    for (let i = 0; i < 28; i++) items.push(new IsoCube(true));

    function loop() {
        ctx.clearRect(0, 0, w, h);
        items.forEach(c => { c.update(); c.draw(); });
        requestAnimationFrame(loop);
    }
    loop();
}