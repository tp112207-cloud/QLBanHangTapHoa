/* ==========================================================================
   TẠP HÓA THANH TRÚC — POS Micro-Interactions, Web Audio SFX & Chart.js
   ========================================================================== */

window.QLBH = (function () {
    const charts = {};
    let audioCtx = null;
    let posKeyHandler = null;
    let dotNetPosRef = null;

    // 1. Theme Management (Synced with localStorage + data-theme)
    function setTheme(mode) {
        const clean = mode === 'dark' ? 'dark' : 'light';
        document.documentElement.setAttribute('data-theme', clean);
        try { localStorage.setItem('qlbh_theme', clean); } catch (e) { }
    }

    function getTheme() {
        return document.documentElement.getAttribute('data-theme') || 'light';
    }

    // 2. Delegated Spotlight Card mouse tracking
    document.addEventListener('mousemove', function (e) {
        const card = e.target.closest ? e.target.closest('.spotlight-card') : null;
        if (!card) return;
        const rect = card.getBoundingClientRect();
        card.style.setProperty('--mouse-x', (e.clientX - rect.left) + 'px');
        card.style.setProperty('--mouse-y', (e.clientY - rect.top) + 'px');
    }, { passive: true });

    // 3. Number Ticker (cubic ease-out ~220ms)
    function formatNum(v, suffix) {
        const rounded = Math.round(v).toLocaleString('en-US');
        return suffix ? (rounded + suffix) : rounded;
    }

    function animateNumber(elId, endValue, suffix) {
        const el = document.getElementById(elId);
        if (!el) return;
        const target = Number(endValue) || 0;
        const start = Number(el.dataset.lastVal || 0);
        el.dataset.lastVal = String(target);
        if (start === target) {
            el.textContent = formatNum(target, suffix);
            return;
        }
        const duration = 220;
        const t0 = performance.now();
        function frame(now) {
            const p = Math.min(1, (now - t0) / duration);
            const eased = 1 - Math.pow(1 - p, 3);
            const cur = start + (target - start) * eased;
            el.textContent = formatNum(cur, suffix);
            if (p < 1) requestAnimationFrame(frame);
            else el.textContent = formatNum(target, suffix);
        }
        requestAnimationFrame(frame);
    }

    // 4. Web Audio API SoundFX (no external MP3 files!)
    let soundEnabled = true;
    try {
        const saved = localStorage.getItem('qlbh_sound');
        if (saved === '0') soundEnabled = false;
    } catch (e) { }

    function setSoundEnabled(enabled) {
        soundEnabled = !!enabled;
        try { localStorage.setItem('qlbh_sound', soundEnabled ? '1' : '0'); } catch (e) { }
    }

    function getAudioCtx() {
        if (!audioCtx) {
            const AC = window.AudioContext || window.webkitAudioContext;
            if (AC) audioCtx = new AC();
        }
        if (audioCtx && audioCtx.state === 'suspended') {
            audioCtx.resume().catch(function () { });
        }
        return audioCtx;
    }

    function playTone(freq, startOffset, duration, gainPeak) {
        const ctx = getAudioCtx();
        if (!ctx) return;
        const osc = ctx.createOscillator();
        const gain = ctx.createGain();
        osc.type = 'sine';
        osc.frequency.setValueAtTime(freq, ctx.currentTime + startOffset);
        gain.gain.setValueAtTime(0.0001, ctx.currentTime + startOffset);
        gain.gain.exponentialRampToValueAtTime(gainPeak, ctx.currentTime + startOffset + 0.006);
        gain.gain.exponentialRampToValueAtTime(0.0001, ctx.currentTime + startOffset + duration);
        osc.connect(gain);
        gain.connect(ctx.destination);
        osc.start(ctx.currentTime + startOffset);
        osc.stop(ctx.currentTime + startOffset + duration + 0.01);
    }

    function playBeep() {
        if (!soundEnabled) return;
        try { playTone(1800, 0, 0.055, 0.14); } catch (e) { }
    }

    function playChime() {
        if (!soundEnabled) return;
        try {
            playTone(1318.5, 0, 0.08, 0.15);
            playTone(1760.0, 0.085, 0.18, 0.18);
        } catch (e) { }
    }

    // 5. Auth Login helper (sets HttpOnly Cookie securely via fetch)
    async function login(username, password) {
        const res = await fetch('/api/auth/login', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            credentials: 'same-origin',
            body: JSON.stringify({ username: username || '', password: password || '' })
        });
        return await res.json();
    }

    // 6. Focus helper & scroll bottom for Chatbox
    function focusElement(id) {
        const el = document.getElementById(id);
        if (el) { el.focus(); if (el.select) el.select(); }
    }

    function scrollToBottom(id) {
        const el = document.getElementById(id);
        if (!el) return;
        const doScroll = function () {
            el.scrollTop = el.scrollHeight;
            const anchor = document.getElementById('chat-bottom-anchor');
            if (anchor && anchor.scrollIntoView) {
                anchor.scrollIntoView({ block: 'end', behavior: 'auto' });
            }
        };
        doScroll();
        requestAnimationFrame(doScroll);
        setTimeout(doScroll, 60);
    }

    // 7. POS keyboard shortcuts (F2, F9, F10, ESC)
    function registerPosShortcuts(dotNetHelper) {
        unregisterPosShortcuts();
        dotNetPosRef = dotNetHelper;
        posKeyHandler = function (e) {
            if (e.key === 'F2') {
                e.preventDefault();
                focusElement('pos-barcode-input');
            } else if (e.key === 'F9') {
                e.preventDefault();
                if (dotNetPosRef) dotNetPosRef.invokeMethodAsync('HandleShortcut', 'F9');
            } else if (e.key === 'F10') {
                e.preventDefault();
                if (dotNetPosRef) dotNetPosRef.invokeMethodAsync('HandleShortcut', 'F10');
            } else if (e.key === 'Escape') {
                const openModal = document.querySelector('.modal-backdrop');
                if (openModal) return;
                if (dotNetPosRef) dotNetPosRef.invokeMethodAsync('HandleShortcut', 'ESC');
            }
        };
        document.addEventListener('keydown', posKeyHandler);
    }

    function unregisterPosShortcuts() {
        if (posKeyHandler) {
            document.removeEventListener('keydown', posKeyHandler);
            posKeyHandler = null;
        }
        dotNetPosRef = null;
    }

    // 8. Chart.js Revenue/Profit renderer (with crisp Canvas fallback if offline)
    function renderChart(canvasId, type, labels, series1, label1, series2, label2, isDark) {
        const canvas = document.getElementById(canvasId);
        if (!canvas) return;
        if (charts[canvasId]) {
            try { charts[canvasId].destroy(); } catch (e) { }
            delete charts[canvasId];
        }

        const textCol = isDark ? '#A1A1AA' : '#475569';
        const gridCol = isDark ? 'rgba(255,255,255,0.06)' : 'rgba(15,23,42,0.07)';

        if (window.Chart) {
            const ctx = canvas.getContext('2d');
            const grad = ctx.createLinearGradient(0, 0, 0, canvas.parentElement.clientHeight || 220);
            grad.addColorStop(0, 'rgba(16, 185, 129, 0.32)');
            grad.addColorStop(1, 'rgba(16, 185, 129, 0.0)');

            const datasets = [{
                label: label1 || 'Doanh thu',
                data: series1 || [],
                borderColor: '#10B981',
                backgroundColor: type === 'line' ? grad : '#10B981',
                fill: type === 'line',
                tension: 0.38,
                borderWidth: type === 'line' ? 2.6 : 0,
                borderRadius: type === 'bar' ? 6 : 0,
                pointRadius: type === 'line' ? 3 : 0,
                pointHoverRadius: 6,
                pointBackgroundColor: '#10B981',
                pointBorderColor: isDark ? '#09090B' : '#FFFFFF',
                pointBorderWidth: 2
            }];

            if (series2 && series2.length > 0) {
                datasets.push({
                    label: label2 || 'Lợi nhuận gộp',
                    data: series2,
                    borderColor: '#0284C7',
                    backgroundColor: type === 'line' ? 'rgba(2, 132, 199, 0.14)' : '#0284C7',
                    fill: type === 'line',
                    tension: 0.38,
                    borderWidth: type === 'line' ? 2.2 : 0,
                    borderRadius: type === 'bar' ? 6 : 0,
                    pointRadius: 2.5,
                    pointHoverRadius: 5
                });
            }

            charts[canvasId] = new Chart(ctx, {
                type: type === 'line' ? 'line' : 'bar',
                data: { labels: labels || [], datasets: datasets },
                options: {
                    responsive: true,
                    maintainAspectRatio: false,
                    interaction: { mode: 'index', intersect: false },
                    plugins: {
                        legend: {
                            display: datasets.length > 1,
                            labels: { color: textCol, font: { family: 'Be Vietnam Pro, Segoe UI', size: 11, weight: '600' } }
                        },
                        tooltip: {
                            backgroundColor: isDark ? 'rgba(24, 24, 27, 0.92)' : 'rgba(15, 23, 42, 0.92)',
                            titleColor: '#34D399',
                            bodyColor: '#F8FAFC',
                            borderColor: 'rgba(16, 185, 129, 0.35)',
                            borderWidth: 1,
                            padding: 10,
                            cornerRadius: 9,
                            callbacks: {
                                label: function (c) {
                                    return c.dataset.label + ': ' + Number(c.raw || 0).toLocaleString('en-US') + ' ₫';
                                }
                            }
                        }
                    },
                    scales: {
                        x: { grid: { display: false }, ticks: { color: textCol, font: { size: 11 } } },
                        y: {
                            beginAtZero: true,
                            grid: { color: gridCol },
                            ticks: {
                                color: textCol,
                                font: { size: 10.5 },
                                callback: function (v) { return Number(v).toLocaleString('en-US'); }
                            }
                        }
                    }
                }
            });
        } else {
            // Clean offline Canvas 2D fallback
            const rect = canvas.parentElement.getBoundingClientRect();
            canvas.width = Math.max(300, rect.width - 20);
            canvas.height = Math.max(160, rect.height - 16);
            const ctx = canvas.getContext('2d');
            ctx.clearRect(0, 0, canvas.width, canvas.height);
            const maxVal = Math.max(10000, ...series1.concat(series2 || [0]));
            const padL = 56, padB = 26, padT = 14, padR = 12;
            const w = canvas.width - padL - padR;
            const h = canvas.height - padT - padB;
            const step = labels.length > 0 ? w / labels.length : w;

            ctx.strokeStyle = gridCol;
            ctx.fillStyle = textCol;
            ctx.font = '11px Segoe UI';
            for (let i = 0; i <= 4; i++) {
                const y = padT + h - (h * i / 4);
                ctx.beginPath(); ctx.moveTo(padL, y); ctx.lineTo(canvas.width - padR, y); ctx.stroke();
                ctx.fillText(Math.round(maxVal * i / 4).toLocaleString('en-US'), 4, y + 4);
            }
            for (let i = 0; i < labels.length; i++) {
                const bw = Math.min(28, step * 0.35);
                const cx = padL + (i + 0.5) * step;
                const bh = (series1[i] / maxVal) * h;
                ctx.fillStyle = '#10B981';
                ctx.fillRect(cx - bw - 2, padT + h - bh, bw, bh);
                if (series2 && series2[i] !== undefined) {
                    const bh2 = (series2[i] / maxVal) * h;
                    ctx.fillStyle = '#0284C7';
                    ctx.fillRect(cx + 2, padT + h - bh2, bw, bh2);
                }
                ctx.fillStyle = textCol;
                ctx.textAlign = 'center';
                ctx.fillText(labels[i], cx, canvas.height - 8);
                ctx.textAlign = 'left';
            }
        }
    }

    // 9. Thermal Receipt Print (@page K58 / K80)
    function printThermal(paperSize) {
        const styleId = 'dynamic-print-page';
        let st = document.getElementById(styleId);
        if (!st) {
            st = document.createElement('style');
            st.id = styleId;
            document.head.appendChild(st);
        }
        const mm = (paperSize === 'K58') ? '58mm' : '80mm';
        st.textContent = '@page { size: ' + mm + ' auto; margin: 0mm; }';
        setTimeout(function () { window.print(); }, 60);
    }

    // 10. CSV Download (UTF-8 BOM for Vietnamese Excel)
    function downloadCsv(filename, csvContent) {
        const bom = '\uFEFF';
        const blob = new Blob([bom + csvContent], { type: 'text/csv;charset=utf-8;' });
        const url = URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url;
        a.download = filename;
        document.body.appendChild(a);
        a.click();
        document.body.removeChild(a);
        URL.revokeObjectURL(url);
    }

    return {
        setTheme, getTheme, animateNumber,
        setSoundEnabled, playBeep, playChime,
        login, focusElement, scrollToBottom,
        registerPosShortcuts, unregisterPosShortcuts,
        renderChart, printThermal, downloadCsv
    };
})();
