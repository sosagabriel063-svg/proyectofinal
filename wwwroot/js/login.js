(() => {
    'use strict';

    const split = document.getElementById('loginSplit');
    const stage = document.getElementById('loginStage');
    const cabeza = document.getElementById('botCabeza');
    const ojos = document.getElementById('botOjos');
    if (!split || !stage || !cabeza || !ojos) return;

    function mirarHacia(clientX, clientY) {
        if (split.classList.contains('is-secret')) return;

        const r = stage.getBoundingClientRect();
        const px = ((clientX - r.left) / r.width) * 100;
        const py = ((clientY - r.top) / r.height) * 100;
        stage.style.setProperty('--mx', `${Math.max(0, Math.min(100, px))}%`);
        stage.style.setProperty('--my', `${Math.max(0, Math.min(100, py))}%`);

        const dx = Math.max(-1, Math.min(1, (clientX - (r.left + r.width / 2)) / 220));
        const dy = Math.max(-1, Math.min(1, (clientY - (r.top + r.height / 2)) / 200));

        cabeza.style.transform = `rotate(${dx * 16}deg) translate(${dx * 5}px, ${dy * 4}px)`;
        ojos.style.transform = `translate(${dx * 7}px, ${dy * 5}px)`;
    }

    function dormir() {
        if (split.matches(':focus-within')) return;
        split.classList.remove('is-awake');
        cabeza.style.transform = 'rotate(-26deg)';
        ojos.style.transform = 'translate(0, 0)';
        stage.style.setProperty('--mx', '50%');
        stage.style.setProperty('--my', '50%');
    }

    split.addEventListener('mousemove', (e) => {
        split.classList.add('is-awake');
        mirarHacia(e.clientX, e.clientY);
    });

    split.addEventListener('mouseleave', dormir);

    split.querySelectorAll('input').forEach((inp) => {
        inp.addEventListener('focus', () => {
            if (inp.type === 'password') {
                split.classList.remove('is-awake');
                split.classList.add('is-secret');
            } else {
                split.classList.remove('is-secret');
                split.classList.add('is-awake');
                const r = inp.getBoundingClientRect();
                mirarHacia(r.left + 40, r.top + r.height / 2);
            }
        });

        inp.addEventListener('blur', () => {
            split.classList.remove('is-secret');
            dormir();
        });
    });
})();