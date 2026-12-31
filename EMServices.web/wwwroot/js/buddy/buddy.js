// Counts down each request. The server decides when it has really expired.
const timers = document.querySelectorAll('[data-seconds]');
const started = Date.now();

function tick() {
    timers.forEach(timer => {
        const left = Math.max(0, Number(timer.dataset.seconds) - Math.floor((Date.now() - started) / 1000));
        timer.textContent = `${Math.floor(left / 60)}:${String(left % 60).padStart(2, '0')}`;
        if (left === 0) location.reload();
    });
}

tick();
setInterval(tick, 1000);

setTimeout(() => document.querySelector('.buddy-toast')?.remove(), 4000);
