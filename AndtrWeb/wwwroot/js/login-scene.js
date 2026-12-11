// Animated login scene: draws on a canvas laid exactly over login-heart.jpg (1200 x 654).
// Everything is drawn in the picture's own coordinates, so it lines up at any window size.
(function () {
    const W = 1200, H = 654, DPR = 2;
    const canvas = document.getElementById("scene");
    if (!canvas) return;
    canvas.width = W * DPR;
    canvas.height = H * DPR;
    const ctx = canvas.getContext("2d");
    ctx.scale(DPR, DPR);
    const reduceMotion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;

    // Small seeded random generator so the scene looks the same on every run
    let seed = 7;
    const rand = () => (seed = (seed * 16807) % 2147483647) / 2147483647;

    // ---------- Heartbeat ("lub-dub", about 72 beats per minute) ----------
    const BEAT_SECONDS = 0.83, BEAT_SIZE = 0.04;
    const bump = (p, centre, width) => Math.exp(-Math.pow((p - centre) / width, 2));
    function beat(t) {                       // 0 at rest, about 1 at the strongest point of a beat
        const p = (t % BEAT_SECONDS) / BEAT_SECONDS;
        return Math.min(1, bump(p, 0.08, 0.055) + 0.6 * bump(p, 0.31, 0.05));
    }

    // A copy of the heart area of the picture, enlarged a little on each beat and faded at the edges
    const bgImage = document.querySelector(".scene img");
    const HB = { x: 590, y: 50, w: 340, h: 480 };
    const heartLayer = document.createElement("canvas");
    heartLayer.width = HB.w * DPR;
    heartLayer.height = HB.h * DPR;
    const hctx = heartLayer.getContext("2d");
    function drawBeatingHeart(f) {
        if (!bgImage || !bgImage.complete || !bgImage.naturalWidth) return;
        const k = bgImage.naturalWidth / W;            // picture pixels per scene unit
        const s = 1 + BEAT_SIZE * f;
        const cx = 760 - HB.x, cy = 290 - HB.y;        // centre of the heart inside the layer
        hctx.setTransform(1, 0, 0, 1, 0, 0);
        hctx.globalCompositeOperation = "source-over";
        hctx.clearRect(0, 0, heartLayer.width, heartLayer.height);
        hctx.save();
        hctx.scale(DPR, DPR);
        hctx.translate(cx, cy); hctx.scale(s, s); hctx.translate(-cx, -cy);
        hctx.drawImage(bgImage, HB.x * k, HB.y * k, HB.w * k, HB.h * k, 0, 0, HB.w, HB.h);
        hctx.restore();
        // soft oval mask so the enlarged copy blends into the picture
        hctx.save();
        hctx.globalCompositeOperation = "destination-in";
        hctx.scale(DPR, DPR);
        hctx.translate(cx, cy); hctx.scale(1, 225 / 140);
        const m = hctx.createRadialGradient(0, 0, 0, 0, 0, 140);
        m.addColorStop(0, "#000"); m.addColorStop(0.7, "#000"); m.addColorStop(1, "rgba(0,0,0,0)");
        hctx.fillStyle = m;
        hctx.fillRect(-200, -300, 400, 600);
        hctx.restore();
        ctx.drawImage(heartLayer, HB.x, HB.y, HB.w, HB.h);
    }

    // ---------- Floating sparkles around the heart ----------
    const HEART = { x: 760, y: 300 };
    const sparkles = Array.from({ length: 70 }, () => ({
        angle: rand() * Math.PI * 2,
        radius: 90 + rand() * 150,          // distance from the heart
        height: (rand() - 0.5) * 300,       // up/down offset
        speed: 0.08 + rand() * 0.18,        // orbit speed (radians per second)
        size: 1.2 + rand() * 2.6,
        twinkle: rand() * 6.28,
        twinkleSpeed: 1.2 + rand() * 2.5
    }));

    function drawStar(x, y, size, alpha) {
        ctx.save();
        ctx.globalAlpha = alpha;
        ctx.strokeStyle = "#dff8ff";
        ctx.fillStyle = "#ffffff";
        ctx.lineWidth = 0.9;
        ctx.shadowColor = "#7edcf0";
        ctx.shadowBlur = 8;
        ctx.beginPath();
        ctx.moveTo(x - size * 3, y); ctx.lineTo(x + size * 3, y);
        ctx.moveTo(x, y - size * 3); ctx.lineTo(x, y + size * 3);
        ctx.stroke();
        ctx.beginPath();
        ctx.arc(x, y, size * 0.7, 0, Math.PI * 2);
        ctx.fill();
        ctx.restore();
    }

    function drawSparkles(t) {
        // Back half is drawn dimmer and smaller, front half brighter: this gives the "turning" look
        for (const s of sparkles) {
            const a = s.angle + t * s.speed;
            const depth = Math.sin(a);                       // -1 = behind, 1 = in front
            const x = HEART.x + Math.cos(a) * s.radius;
            const y = HEART.y + s.height + depth * s.radius * 0.18;
            const tw = 0.5 + 0.5 * Math.sin(t * s.twinkleSpeed + s.twinkle);
            const alpha = (0.25 + 0.75 * tw) * (0.45 + 0.55 * (depth + 1) / 2);
            drawStar(x, y, s.size * (0.7 + 0.3 * (depth + 1) / 2), alpha);
        }
    }

    // ---------- Glowing ring turning around the heart ----------
    function drawOrbitRing(t, f) {
        const cx = HEART.x, cy = 330, rx = 190 * (1 + 0.04 * f), ry = 38 * (1 + 0.04 * f);
        ctx.save();
        ctx.globalCompositeOperation = "lighter";
        for (let i = 0; i < 46; i++) {
            const a = t * 0.9 + (i / 46) * Math.PI * 2;
            const depth = Math.sin(a);
            const x = cx + Math.cos(a) * rx;
            const y = cy + depth * ry;
            const alpha = 0.12 + 0.55 * (depth + 1) / 2;
            const r = 1.2 + 1.6 * (depth + 1) / 2;
            ctx.fillStyle = "rgba(126, 220, 240," + alpha + ")";
            ctx.shadowColor = "#7edcf0";
            ctx.shadowBlur = 10;
            ctx.beginPath();
            ctx.arc(x, y, r, 0, Math.PI * 2);
            ctx.fill();
        }
        ctx.restore();
    }

    // ---------- Light sweep and glow on the heart ----------
    function drawHeartGlow(t, f) {
        ctx.save();
        ctx.globalCompositeOperation = "lighter";
        const pulse = f;
        const g = ctx.createRadialGradient(HEART.x, HEART.y, 20, HEART.x, HEART.y, 210);
        g.addColorStop(0, "rgba(90, 200, 235," + (0.08 + 0.16 * pulse) + ")");
        g.addColorStop(1, "rgba(90, 200, 235, 0)");
        ctx.fillStyle = g;
        ctx.fillRect(HEART.x - 230, HEART.y - 230, 460, 460);

        // Scan line that travels up the heart, clipped to the heart's shape
        ctx.beginPath();
        ctx.ellipse(HEART.x + 5, 285, 125, 190, 0, 0, Math.PI * 2);
        ctx.clip();
        const y = 480 - ((t * 70) % 420);
        const sg = ctx.createLinearGradient(0, y - 28, 0, y + 28);
        sg.addColorStop(0, "rgba(160, 235, 255, 0)");
        sg.addColorStop(0.5, "rgba(160, 235, 255, 0.16)");
        sg.addColorStop(1, "rgba(160, 235, 255, 0)");
        ctx.fillStyle = sg;
        ctx.fillRect(600, y - 28, 320, 56);
        ctx.restore();
    }

    // ---------- Animated charts (screen on the wall and tablet on the desk) ----------
    // The picture (login-scene.jpg) has these two charts painted out. Here they are drawn again, moving.
    // Each chart is drawn small and scaled up, and mixed in lightly, so it blurs like the rest of the picture.
    const wall = { x: 884, y: 40, w: 262, h: 150, bars: 32, scale: 4 };
    const tablet = { x: 180, y: 526, w: 280, h: 56, strips: 7, scale: 4 };
    for (const c of [wall, tablet]) {
        c.buf = document.createElement("canvas");
        c.buf.width = Math.round(c.w / c.scale);
        c.buf.height = Math.round(c.h / c.scale);
        c.ctx = c.buf.getContext("2d");
    }
    wall.phase = Array.from({ length: wall.bars }, () => rand() * 6.28);
    wall.rate = Array.from({ length: wall.bars }, () => 0.7 + rand() * 1.5);
    // The shape of the original chart: a few peaks that stay in place
    wall.shape = Array.from({ length: wall.bars }, (_, i) =>
        0.62 + 0.25 * Math.sin(i * 0.5) + 0.13 * Math.sin(i * 1.6 + 1));
    tablet.phase = Array.from({ length: tablet.strips }, () => rand() * 6.28);
    tablet.rate = Array.from({ length: tablet.strips }, () => 0.9 + rand() * 1.3);

    function drawWall(t) {
        const b = wall.ctx, s = 1 / wall.scale;
        b.clearRect(0, 0, wall.buf.width, wall.buf.height);
        b.save();
        b.scale(s, s);
        b.translate(-wall.x, -wall.y);
        // Bars stand on a line that tilts up to the right, matching the tilt of the screen
        const left = 896, right = 1132, pitch = (right - left) / wall.bars;
        for (let i = 0; i < wall.bars; i++) {
            const x = left + i * pitch;
            const base = 181 - 0.1 * (x - left);
            const wave = 0.5 + 0.5 * Math.sin(t * wall.rate[i] + wall.phase[i]);
            const hgt = 118 * wall.shape[i] * (0.3 + 0.7 * wave);
            const g = b.createLinearGradient(0, base - hgt, 0, base);
            g.addColorStop(0, "rgba(176,214,232,0.80)");
            g.addColorStop(1, "rgba(120,168,194,0.70)");
            b.fillStyle = g;
            b.fillRect(x, base - hgt, pitch * 1.05, hgt);
        }
        b.restore();
        ctx.save();
        ctx.imageSmoothingEnabled = true;
        ctx.drawImage(wall.buf, wall.x, wall.y, wall.w, wall.h);
        ctx.restore();
    }

    function drawTablet(t) {
        const b = tablet.ctx, s = 1 / tablet.scale;
        b.clearRect(0, 0, tablet.buf.width, tablet.buf.height);
        b.save();
        b.scale(s, s);
        b.translate(-tablet.x, -tablet.y);
        // Stacked strips that slide in and out, set at the angle of the tablet
        for (let i = 0; i < tablet.strips; i++) {
            const wave = 0.5 + 0.5 * Math.sin(t * tablet.rate[i] * 1.3 + tablet.phase[i]);
            const y = 540 + i * 4.8;
            const x0 = 192 + i * 19;
            const x1 = 272 + i * 22 + 34 * wave;
            b.fillStyle = "rgba(228,242,250,0.92)";
            b.beginPath();
            b.moveTo(x0, y); b.lineTo(x1, y + 0.8); b.lineTo(x1, y + 3.4); b.lineTo(x0, y + 2.6);
            b.closePath(); b.fill();
        }
        b.restore();
        ctx.save();
        ctx.imageSmoothingEnabled = true;
        ctx.drawImage(tablet.buf, tablet.x, tablet.y, tablet.w, tablet.h);
        ctx.restore();
    }

    // ---------- Main loop ----------
    function frame(ms) {
        const t = ms / 1000;
        const f = beat(t);
        ctx.clearRect(0, 0, W, H);
        drawBeatingHeart(f);
        drawWall(t);
        drawTablet(t);
        drawHeartGlow(t, f);
        //drawOrbitRing(t, f);
        drawSparkles(t);
        if (!reduceMotion) requestAnimationFrame(frame);
    }
    requestAnimationFrame(frame);
})();