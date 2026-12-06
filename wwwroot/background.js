(() => {
    if (window.__questBgInit) return;
    window.__questBgInit = true;

    const canvas = document.getElementById('quest-bg-canvas');
    if (!canvas) return;
    const ctx = canvas.getContext('2d');
    if (!ctx) return;

    const COLORS = ['#38BDF8', '#F59E0B', '#22C55E', '#FACC15', '#A78BFA'];
    const MAX_LINK_DIST = 130;
    const MOUSE_LINK_DIST = 160;
    const BASE_NODE_COUNT = 44;

    let width = 0;
    let height = 0;
    let dpr = 1;
    let nodes = [];
    let bursts = [];
    let exhaust = [];
    let mouse = { x: -9999, y: -9999, active: false };
    let rafId = null;

    const keys = { up: false, down: false, left: false, right: false };

    const ship = {
        x: 0,
        y: 0,
        vx: 0.25,
        vy: -0.1,
        angle: -0.35,
        controlled: false,
        hitRadius: 24
    };

    const motionQuery = window.matchMedia('(prefers-reduced-motion: reduce)');
    let reducedMotion = motionQuery.matches;

    function resize() {
        dpr = Math.min(window.devicePixelRatio || 1, 2);
        width = window.innerWidth;
        height = window.innerHeight;
        canvas.width = Math.floor(width * dpr);
        canvas.height = Math.floor(height * dpr);
        canvas.style.width = width + 'px';
        canvas.style.height = height + 'px';
        ctx.setTransform(dpr, 0, 0, dpr, 0, 0);

        if (ship.x === 0 && ship.y === 0) {
            ship.x = Math.max(280, width * 0.72);
            ship.y = Math.max(180, height * 0.65);
        }
    }

    function createNodes() {
        const count = Math.max(22, Math.min(BASE_NODE_COUNT, Math.floor((width * height) / 30000)));
        nodes = [];
        for (let i = 0; i < count; i++) {
            nodes.push({
                x: Math.random() * width,
                y: Math.random() * height,
                vx: (Math.random() - 0.5) * 0.35,
                vy: (Math.random() - 0.5) * 0.35,
                size: Math.random() < 0.3 ? 4 : 3,
                color: COLORS[i % COLORS.length]
            });
        }
    }

    function spawnBurst(x, y) {
        if (reducedMotion) return;
        const count = 14;
        for (let i = 0; i < count; i++) {
            const angle = (Math.PI * 2 * i) / count + (Math.random() - 0.5) * 0.4;
            const speed = 1.2 + Math.random() * 2.4;
            bursts.push({
                x,
                y,
                vx: Math.cos(angle) * speed,
                vy: Math.sin(angle) * speed,
                size: Math.random() < 0.5 ? 3 : 4,
                color: COLORS[Math.floor(Math.random() * COLORS.length)],
                life: 1.0
            });
        }
    }

    function spawnExhaust() {
        if (reducedMotion) return;
        const backX = ship.x - Math.cos(ship.angle) * 11;
        const backY = ship.y - Math.sin(ship.angle) * 11;
        const spread = (Math.random() - 0.5) * 0.5;
        const speed = 1.2 + Math.random() * 1.4;
        exhaust.push({
            x: backX,
            y: backY,
            vx: -Math.cos(ship.angle + spread) * speed + ship.vx * 0.2,
            vy: -Math.sin(ship.angle + spread) * speed + ship.vy * 0.2,
            size: Math.random() < 0.5 ? 3 : 2,
            color: Math.random() < 0.5 ? '#F59E0B' : '#FACC15',
            life: 0.9
        });
    }

    function isInteractiveTarget(target) {
        if (!target || !(target instanceof Element)) return true;
        return Boolean(target.closest(
            'a, button, input, textarea, select, label, [role="button"], .sidebar, .card, .nodemap-canvas, .nodemap-panel, .diagram-node, table, form'
        ));
    }

    function isTypingTarget(target) {
        if (!target || !(target instanceof Element)) return false;
        return Boolean(target.closest('input, textarea, select, [contenteditable="true"]'));
    }

    function updateShip() {
        if (reducedMotion) return;

        if (ship.controlled) {
            const turnSpeed = 0.055;
            if (keys.left) ship.angle -= turnSpeed;
            if (keys.right) ship.angle += turnSpeed;

            if (keys.up) {
                ship.vx += Math.cos(ship.angle) * 0.14;
                ship.vy += Math.sin(ship.angle) * 0.14;
                if (Math.random() < 0.85) spawnExhaust();
            }

            if (keys.down) {
                ship.vx *= 0.91;
                ship.vy *= 0.91;
            } else {
                ship.vx *= 0.985;
                ship.vy *= 0.985;
            }

            const maxSpeed = 5.2;
            const speed = Math.hypot(ship.vx, ship.vy);
            if (speed > maxSpeed) {
                ship.vx = (ship.vx / speed) * maxSpeed;
                ship.vy = (ship.vy / speed) * maxSpeed;
            }
        } else {
            // Gentle autopilot cruise
            ship.angle += 0.0025;
            ship.vx = Math.cos(ship.angle) * 0.45;
            ship.vy = Math.sin(ship.angle) * 0.45;
        }

        ship.x += ship.vx;
        ship.y += ship.vy;

        // Wrap around viewport edges
        const pad = 20;
        if (ship.x < -pad) ship.x = width + pad;
        if (ship.x > width + pad) ship.x = -pad;
        if (ship.y < -pad) ship.y = height + pad;
        if (ship.y > height + pad) ship.y = -pad;
    }

    function drawShip() {
        ctx.save();
        ctx.translate(ship.x, ship.y);

        if (ship.controlled) {
            ctx.save();
            ctx.strokeStyle = 'rgba(56, 189, 248, 0.55)';
            ctx.lineWidth = 1;
            ctx.setLineDash([4, 3]);
            ctx.beginPath();
            ctx.arc(0, 0, 19, 0, Math.PI * 2);
            ctx.stroke();
            ctx.restore();
        }

        ctx.rotate(ship.angle);

        // Subtle hull shadow/glow
        ctx.fillStyle = ship.controlled ? '#38BDF8' : 'rgba(56, 189, 248, 0.72)';
        ctx.beginPath();
        ctx.moveTo(12, 0);
        ctx.lineTo(-9, -7);
        ctx.lineTo(-5, 0);
        ctx.lineTo(-9, 7);
        ctx.closePath();
        ctx.fill();

        // Cockpit accent
        ctx.fillStyle = '#FACC15';
        ctx.fillRect(1, -2, 4, 4);

        ctx.restore();

        if (ship.controlled) {
            ctx.save();
            ctx.font = '600 11px Inter, system-ui, sans-serif';
            ctx.fillStyle = 'rgba(148, 163, 184, 0.85)';
            ctx.fillText('PILOT · ↑↓←→ · ESC', 16, height - 16);
            ctx.restore();
        }
    }

    function drawFrame() {
        ctx.clearRect(0, 0, width, height);

        for (let i = 0; i < nodes.length; i++) {
            const a = nodes[i];
            if (!reducedMotion) {
                a.x += a.vx;
                a.y += a.vy;
                if (a.x < 0 || a.x > width) a.vx *= -1;
                if (a.y < 0 || a.y > height) a.vy *= -1;
                a.x = Math.max(0, Math.min(width, a.x));
                a.y = Math.max(0, Math.min(height, a.y));
            }

            for (let j = i + 1; j < nodes.length; j++) {
                const b = nodes[j];
                const dist = Math.hypot(a.x - b.x, a.y - b.y);
                if (dist < MAX_LINK_DIST) {
                    const alpha = (1 - dist / MAX_LINK_DIST) * 0.2;
                    ctx.strokeStyle = `rgba(56, 189, 248, ${alpha.toFixed(3)})`;
                    ctx.lineWidth = 1;
                    ctx.beginPath();
                    ctx.moveTo(a.x, a.y);
                    ctx.lineTo(b.x, b.y);
                    ctx.stroke();
                }
            }

            if (mouse.active && !reducedMotion) {
                const dist = Math.hypot(a.x - mouse.x, a.y - mouse.y);
                if (dist < MOUSE_LINK_DIST) {
                    const alpha = (1 - dist / MOUSE_LINK_DIST) * 0.35;
                    ctx.strokeStyle = `rgba(250, 204, 21, ${alpha.toFixed(3)})`;
                    ctx.lineWidth = 1;
                    ctx.beginPath();
                    ctx.moveTo(a.x, a.y);
                    ctx.lineTo(mouse.x, mouse.y);
                    ctx.stroke();
                }
            }
        }

        for (const n of nodes) {
            ctx.fillStyle = n.color;
            ctx.globalAlpha = 0.6;
            ctx.fillRect(Math.round(n.x - n.size / 2), Math.round(n.y - n.size / 2), n.size, n.size);
        }
        ctx.globalAlpha = 1;

        for (let i = exhaust.length - 1; i >= 0; i--) {
            const p = exhaust[i];
            p.x += p.vx;
            p.y += p.vy;
            p.life -= 0.045;
            if (p.life <= 0) {
                exhaust.splice(i, 1);
                continue;
            }
            ctx.globalAlpha = p.life;
            ctx.fillStyle = p.color;
            ctx.fillRect(Math.round(p.x), Math.round(p.y), p.size, p.size);
        }
        ctx.globalAlpha = 1;

        for (let i = bursts.length - 1; i >= 0; i--) {
            const p = bursts[i];
            p.x += p.vx;
            p.y += p.vy;
            p.vx *= 0.95;
            p.vy *= 0.95;
            p.life -= 0.028;
            if (p.life <= 0) {
                bursts.splice(i, 1);
                continue;
            }
            ctx.globalAlpha = p.life;
            ctx.fillStyle = p.color;
            ctx.fillRect(Math.round(p.x), Math.round(p.y), p.size, p.size);
        }
        ctx.globalAlpha = 1;

        updateShip();
        drawShip();

        if (!reducedMotion) {
            rafId = window.requestAnimationFrame(drawFrame);
        }
    }

    function start() {
        if (rafId !== null) {
            window.cancelAnimationFrame(rafId);
            rafId = null;
        }
        drawFrame();
    }

    window.addEventListener('resize', () => {
        resize();
        if (reducedMotion) drawFrame();
    });

    window.addEventListener('pointermove', (e) => {
        mouse.x = e.clientX;
        mouse.y = e.clientY;
        mouse.active = true;
    }, { passive: true });

    window.addEventListener('pointerleave', () => {
        mouse.active = false;
    });

    window.addEventListener('click', (e) => {
        if (isInteractiveTarget(e.target)) {
            if (ship.controlled) {
                ship.controlled = false;
                keys.up = keys.down = keys.left = keys.right = false;
            }
            return;
        }

        const distToShip = Math.hypot(e.clientX - ship.x, e.clientY - ship.y);
        if (distToShip <= ship.hitRadius && !reducedMotion) {
            ship.controlled = !ship.controlled;
            if (!ship.controlled) {
                keys.up = keys.down = keys.left = keys.right = false;
            }
            return;
        }

        spawnBurst(e.clientX, e.clientY);
    });

    window.addEventListener('keydown', (e) => {
        if (!ship.controlled || isTypingTarget(e.target)) return;

        if (e.key === 'Escape') {
            ship.controlled = false;
            keys.up = keys.down = keys.left = keys.right = false;
            return;
        }

        if (e.key === 'ArrowUp' || e.key === 'w' || e.key === 'W') { keys.up = true; e.preventDefault(); }
        if (e.key === 'ArrowDown' || e.key === 's' || e.key === 'S') { keys.down = true; e.preventDefault(); }
        if (e.key === 'ArrowLeft' || e.key === 'a' || e.key === 'A') { keys.left = true; e.preventDefault(); }
        if (e.key === 'ArrowRight' || e.key === 'd' || e.key === 'D') { keys.right = true; e.preventDefault(); }
    });

    window.addEventListener('keyup', (e) => {
        if (e.key === 'ArrowUp' || e.key === 'w' || e.key === 'W') keys.up = false;
        if (e.key === 'ArrowDown' || e.key === 's' || e.key === 'S') keys.down = false;
        if (e.key === 'ArrowLeft' || e.key === 'a' || e.key === 'A') keys.left = false;
        if (e.key === 'ArrowRight' || e.key === 'd' || e.key === 'D') keys.right = false;
    });

    motionQuery.addEventListener('change', (e) => {
        reducedMotion = e.matches;
        if (reducedMotion) ship.controlled = false;
        bursts = [];
        exhaust = [];
        start();
    });

    resize();
    createNodes();
    start();
})();
