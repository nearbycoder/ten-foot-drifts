/* Snow that lies on the page and can be ploughed. Every zone ([data-snow]) keeps a height field on the graphics chip. A small lorry follows the pointer, cuts a lane, and throws what it
   cut to the side as a bank. Snow is only a dusting over words, and melts off by itself. Without WebGL 2, or with reduced motion, there is simply no snow. Nothing is drawn while nothing moves. */
(function () {
  "use strict";
  var KEEP = /[?&]snow=keep/.test(location.search), ZONES = [], off = false, calm = matchMedia("(prefers-reduced-motion: reduce)"), LIGHT = [-0.56, -0.62];

  var VS = "#version 300 es\nin vec2 a; void main() { gl_Position = vec4(a, 0., 1.); }";
  var HEAD = "#version 300 es\nprecision highp float; precision highp sampler2D; uniform vec2 Z; uniform sampler2D H, B, N; out vec4 o;\n" +
    "float n1(vec2 p) { return texture(N, p / 256.).r; } float fb(vec2 p) { return n1(p) * .5 + n1(p * 2.07 + 31.) * .28 + n1(p * 4.3 + 77.) * .22; }\n";
  // what falls in the beginning (r), what stays for good (g), how fast the rest goes (b), and where the words are (a)
  var BASE = HEAD + "uniform vec2 S; uniform vec4 R[20]; uniform float X[20]; uniform vec4 G[4]; uniform int C, K; void main() { vec2 p = gl_FragCoord.xy / S * Z, u = p / Z;\n" +
    "float w = 0.; for (int i = 0; i < 20; i++) { if (i >= C) break; vec2 q = abs(p - R[i].xy) - R[i].zw; q += 14.; float d = length(max(q, 0.)) + min(max(q.x, q.y), 0.) - 14. + (n1(p * .62) - .5) * 26. + (n1(p * 1.9 + 60.) - .5) * 9.; w = max(w, 1. - smoothstep(-4., X[i] + 6., d)); }\n" +
    "float big = n1(p * .052), mid = fb(p * .5 + 9.), lie = .66 + 1.5 * (n1(p * vec2(.040, .062) + 90.) - .5) + .10 * (n1(p * .22 + 9.) - .5); lie = max(lie, .22); float e = .0, wob = (n1(p * .11 + 50.) - .5) * .8 + (n1(p * .42 + 50.) - .5) * .25;\n" +
    "if (K == 0) { e = max(smoothstep(.80, 1.02, u.y + wob * .28 + .06 * smoothstep(.45, 1., u.x)), smoothstep(.90, 1.03, u.x + wob * .26)); e = max(e, smoothstep(.07, -.03, u.y + wob * .2) * .8); }\n" +
    "if (K == 1) { e = max(smoothstep(.93, 1.02, abs(u.x - .5) * 2. + wob * .3), smoothstep(.0, .2, n1(p * .11 + 20.) - .80) * 1.1); e = max(e, smoothstep(.055, -.01, u.y + wob * .1)); lie *= .82; for (int i = 0; i < 4; i++) { if (G[i].z < 1.) break; float x = (p.x - G[i].x) / G[i].z, top = G[i].y - 9. + 5. * (n1(vec2(p.x * .3, 7.)) - .5), deep = (15. + 26. * n1(vec2(p.x * .13, 40. + float(i) * 30.))) ; deep *= clamp(Z.x / 1100., .5, 1.); float v = (p.y - top) / deep; e = max(e, 1.05 * smoothstep(-.12, .3, v) * smoothstep(1., .5, v) * smoothstep(1.015, .965, abs(x) + .05 * v)); } }\n" +
    "if (K == 2) { float rim = Z.x < 760. ? 20. : .13 * Z.x; e = max(1. - smoothstep(rim * .1, rim, min(p.x, Z.x - p.x) - wob * rim * 1.3), smoothstep(.10, -.01, u.y + wob * .14)); e = max(e, smoothstep(.95, 1., u.y + wob * .06)); lie = lie * .55 * smoothstep(.62, .1, u.y) + .5 * e; }\n" +
    "float dust = .012 + .085 * smoothstep(.35, .75, mid); float ends = K == 0 ? 1. : smoothstep(.01, .10, u.y + wob * .12) * smoothstep(1., .92, u.y + wob * .10); if (K == 2) ends = smoothstep(1., .92, u.y + wob * .10); lie *= ends; e *= ends; float r = mix(max(lie, e * (K == 1 ? .5 : .9)), dust * ends, w); o = vec4(r, e * (1. - w) * (.72 + .7 * (big - .3)), .55 + 1.5 * mid, w); }";
  var LAND = HEAD + "uniform vec2 S; uniform float F; void main() { vec4 b = texelFetch(B, ivec2(gl_FragCoord.xy), 0); o = vec4(mix(b.g, b.r, F), 0., 0., 1.); }";
  var MELT = HEAD + "uniform vec4 T; void main() { ivec2 c = ivec2(gl_FragCoord.xy); vec4 hh = texelFetch(H, c, 0); float h = hh.r; vec4 b = texelFetch(B, c, 0); float to = T.z > .5 ? 0. : b.g;\n" +
    "if (h > to) h = max(to, h - T.x * b.b * (1. + b.a) * (.5 + h)); else h = min(to, h + T.y * (.4 + b.b)); o = vec4(h, hh.g * (1. - T.x * .5), 0., 1.); }";
  // One step of the plough, from A to P (the middle of the blade), heading D, half width W.
  var PLOW = HEAD + "uniform vec2 S, A, P, D; uniform float W, U; void main() { vec2 p = gl_FragCoord.xy / S * Z; vec2 hg = texture(H, p / Z).rg; float h = hg.r; vec2 q = p - P, v = vec2(-D.y, D.x); float t = dot(q, D), l = dot(q, v), s = abs(l) / W;\n" +
    "float go = max(dot(P - A, D), .01) - l * U, bow = -s * s * W * .10; t -= -bow; float back = -max(go, 0.) - 7.;\n" +
    "float lane = (1. - smoothstep(.93, 1.02, s + (n1(p * 3.1) - .5) * .10)) * step(back, t) * (1. - smoothstep(0., 3., t)); float left = .012 * step(.62, n1(p * 1.7 + 11.)) + .006 * smoothstep(.3, .8, n1(vec2(l * 9., 3.)));\n" +
    "float cut = 0.; for (int i = 0; i < 4; i++) { vec2 g = P + D * 9. + v * W * (float(i) - 1.5) * .5; cut += texture(H, g / Z).r * .25; }\n" +
    "float side = (abs(l) - W) / (W * .62); float bank = side > -.05 && side < 1. ? pow(sin(clamp((side + .05) / 1.05, 0., 1.) * 3.1416), .8) : 0.; bank *= smoothstep(-2.5, 2.5, t + go) * (1. - smoothstep(-2.5, 2.5, t)) * (1. - .93 * texture(B, p / Z).a) * (.45 + 1.1 * n1(p * 2.3)) * (l > 0. ? 1.25 : .8);\n" +
    "float rough = max(hg.g, max(bank * min(1., cut * 2.), smoothstep(.82, .95, s) * step(back, t) * step(t, 2.) * step(s, 1.3))); h += bank * min(cut, 1.3) * 1.05 * smoothstep(2.3, 1.5, h); h = mix(h, min(h, left), lane); o = vec4(h, rough, 0., 1.); }";
  var SHOW = HEAD + "uniform float Q; uniform vec4 W; uniform vec3 V; const float K = 25.;\n" +
    "float hh(vec2 p) { float h = texture(H, p / Z).r; vec2 q = p - W.xy; if (V.x > .01 && dot(q, q) < V.y * V.y * 4.) { float t = dot(q, W.zw), l = dot(q, vec2(-W.w, W.z)), s = abs(l) / V.y; t += s * s * V.y * -.10; h += V.x * smoothstep(-5., 3., t) * exp(-max(t, 0.) / (V.y * .30)) * (1. - smoothstep(.85, 1.3, s)) * (.55 + .9 * n1(p * 1.9 - W.zw * V.z)); } return h; }\n" +
    "float hd(vec2 p) { float h = hh(p), g = texture(H, p / Z).g; return h + ((n1(p * 1.1) - .5) * (.03 + .34 * g) + (n1(p * 3.1 + 40.) - .5) * (.012 + .12 * g)) * smoothstep(.0, .25, h); }\n" +
    "void main() { vec2 p = vec2(gl_FragCoord.x, Q * Z.y - gl_FragCoord.y) / Q; float h = hd(p); vec2 L = vec2(-.67, -.742); float sh = 0.; for (int i = 1; i < 8; i++) { float s = float(i) * float(i) * .55 + float(i) * 1.6; sh = max(sh, (hh(p + L * s) - h) * K - s * .62); } sh = smoothstep(0., 7., sh);\n" +
    "float a = smoothstep(.018, .125, h); if (a < .003 && sh < .003) { o = vec4(0.); return; }\n" +
    "float e = 1.5; vec2 g = vec2(hd(p + vec2(e, 0.)) - hd(p - vec2(e, 0.)), hd(p + vec2(0., e)) - hd(p - vec2(0., e))) * K / (2. * e); vec3 n = normalize(vec3(-g, .9)); float d = dot(n, normalize(vec3(L, 1.05)));\n" +
    "float r = 11., av = (hh(p + vec2(r, 0.)) + hh(p - vec2(r, 0.)) + hh(p + vec2(0., r)) + hh(p - vec2(0., r))) * .25, ao = clamp((av - h) * 1.5, 0., 1.), ridge = clamp((h - av) * 1.3, 0., 1.);\n" +
    "float lit = smoothstep(.12, .84, d) * (1. - .82 * sh); vec3 c = mix(vec3(.60, .725, .905), vec3(.985, .985, .99), lit); c = mix(c, vec3(.42, .56, .82), ao * .55 * (1. - .4 * lit)); c = mix(c, vec3(1., .985, .955), ridge * lit * .8); c += .012 - .03 * n1(p * 6.);\n" +
    "c += vec3(.9, .95, 1.) * step(.965, n1(p * 13. + 5.)) * lit * .22; float g2 = sh * .52 * (1. - a); o = vec4(c * a + vec3(.055, .11, .25) * g2, a + g2); }";
  var DOTV = "#version 300 es\nin vec4 a; uniform vec2 Z; uniform float Q; out float k; void main() { vec2 u = a.xy / Z * 2. - 1.; gl_Position = vec4(u.x, -u.y, 0., 1.); gl_PointSize = a.z * Q; k = a.w; }";
  var DOTF = "#version 300 es\nprecision mediump float; in float k; out vec4 o; void main() { vec2 q = gl_PointCoord - .5; float r = length(q) * 2.; float a = (1. - smoothstep(.55, 1., r)) * k; vec3 c = mix(vec3(.62, .75, .94), vec3(1.), smoothstep(.45, -.35, q.x + q.y)); o = vec4(c * a, a); }";

  function rnd(seed) { return function () { seed = (seed * 16807) % 2147483647; return seed / 2147483647; }; }
  var grain = null;                              // tiling noise, smooth at every size it is used at
  function noise() {
    if (grain) return grain; var N = 256, r = rnd(99), v = new Float32Array(N * N), out = new Uint8Array(N * N);
    [[16, 1], [32, .5], [64, .3], [128, .16]].forEach(function (o) {
      var g = new Float32Array(o[0] * o[0]); for (var i = 0; i < g.length; i++) g[i] = r(); var c = N / o[0];
      for (var y = 0; y < N; y++) for (var x = 0; x < N; x++) { var fx = x / c, fy = y / c, ix = Math.floor(fx), iy = Math.floor(fy), tx = fx - ix, ty = fy - iy; tx = tx * tx * (3 - 2 * tx); ty = ty * ty * (3 - 2 * ty); var a = g[iy * o[0] + ix], b = g[iy * o[0] + (ix + 1) % o[0]], d = g[(iy + 1) % o[0] * o[0] + ix], e = g[(iy + 1) % o[0] * o[0] + (ix + 1) % o[0]]; v[y * N + x] += (a + (b - a) * tx + (d - a) * ty + (a - b - d + e) * tx * ty) * o[1]; }
    });
    var lo = 9, hi = -9; v.forEach(function (x) { lo = Math.min(lo, x); hi = Math.max(hi, x); }); for (var i = 0; i < v.length; i++) out[i] = Math.round((v[i] - lo) / (hi - lo) * 255); return grain = out;
  }

  function Zone(el) {
    this.el = el; this.kind = { hero: 0, plates: 1, form: 2 }[el.dataset.snow] || 0; this.seen = false; this.near = false; this.dead = false; this.path = null; this.goal = null; this.dots = []; this.melt = 0; this.gone = false; this.bow = 0;
    this.truck = { x: -400, y: 0, a: 0, v: 0 }; this.last = null;
  }
  Zone.prototype.make = function () {
    var c = this.canvas = document.createElement("canvas"); c.className = "snowcap"; c.setAttribute("aria-hidden", "true");
    var gl = this.gl = c.getContext("webgl2", { alpha: true, premultipliedAlpha: true, antialias: false, depth: false, stencil: false, powerPreference: "low-power" }); if (!gl) return false;
    if (!gl.getExtension("EXT_color_buffer_float") && !gl.getExtension("EXT_color_buffer_half_float")) return false; var self = this;
    c.addEventListener("webglcontextlost", function (e) { e.preventDefault(); self.kill(); });
    function prog(v, f) {
      var p = gl.createProgram(); [[gl.VERTEX_SHADER, v], [gl.FRAGMENT_SHADER, f]].forEach(function (s) { var h = gl.createShader(s[0]); gl.shaderSource(h, s[1]); gl.compileShader(h); gl.attachShader(p, h); }); gl.bindAttribLocation(p, 0, "a"); gl.linkProgram(p);
      if (!gl.getProgramParameter(p, gl.LINK_STATUS)) throw new Error(gl.getProgramInfoLog(p) || "snow"); var u = {}; for (var i = 0, n = gl.getProgramParameter(p, gl.ACTIVE_UNIFORMS); i < n; i++) { var k = gl.getActiveUniform(p, i).name; u[k.replace("[0]", "")] = gl.getUniformLocation(p, k); } return { p: p, u: u };
    }
    try { this.pr = { base: prog(VS, BASE), land: prog(VS, LAND), melt: prog(VS, MELT), plow: prog(VS, PLOW), show: prog(VS, SHOW), dot: prog(DOTV, DOTF) }; } catch (e) { return false; }
    this.tri = gl.createBuffer(); gl.bindBuffer(gl.ARRAY_BUFFER, this.tri); gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 3, -1, -1, 3]), gl.STATIC_DRAW); this.dotb = gl.createBuffer(); gl.enableVertexAttribArray(0);
    this.noise = gl.createTexture(); gl.bindTexture(gl.TEXTURE_2D, this.noise); gl.pixelStorei(gl.UNPACK_ALIGNMENT, 1); gl.texImage2D(gl.TEXTURE_2D, 0, gl.R8, 256, 256, 0, gl.RED, gl.UNSIGNED_BYTE, noise()); gl.generateMipmap(gl.TEXTURE_2D); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR_MIPMAP_LINEAR);
    this.el.appendChild(c);
    var m = this.rig = document.createElement("div"); m.className = "maureen"; m.setAttribute("aria-hidden", "true"); m.innerHTML = '<img class="cast" alt="" src="img/maureen-top.svg"><img class="body" alt="" src="img/maureen-top.svg">'; this.el.appendChild(m); this.cast = m.firstChild;
    this.size(); return true;
  };
  Zone.prototype.tex = function (w, h) {
    var gl = this.gl, t = gl.createTexture(), f = gl.createFramebuffer(); gl.bindTexture(gl.TEXTURE_2D, t); gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA16F, w, h, 0, gl.RGBA, gl.HALF_FLOAT, null);
    [[gl.TEXTURE_MIN_FILTER, gl.LINEAR], [gl.TEXTURE_MAG_FILTER, gl.LINEAR], [gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE], [gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE]].forEach(function (x) { gl.texParameteri(gl.TEXTURE_2D, x[0], x[1]); });
    gl.bindFramebuffer(gl.FRAMEBUFFER, f); gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, t, 0); return { t: t, f: f };
  };
  Zone.prototype.size = function () {
    var gl = this.gl, W = this.W = this.el.clientWidth, H = this.H = this.el.clientHeight, dpr = Math.min(window.devicePixelRatio || 1, 1.5); dpr = Math.min(dpr, Math.sqrt(3.4e6 / (W * H))); this.Q = dpr;
    this.canvas.width = Math.round(W * dpr); this.canvas.height = Math.round(H * dpr); var s = Math.min(.5, 1100 / Math.max(W, H)); if (W < 700) s = Math.min(.75, 1100 / Math.max(W, H)); this.sw = Math.max(8, Math.round(W * s)); this.sh = Math.max(8, Math.round(H * s));
    if (this.a) [this.a, this.b, this.basis].forEach(function (x) { gl.deleteTexture(x.t); gl.deleteFramebuffer(x.f); }); this.a = this.tex(this.sw, this.sh); this.b = this.tex(this.sw, this.sh); this.basis = this.tex(this.sw, this.sh);
    var L = this.len = Math.max(112, Math.min(290, 82 + W * .083)); this.rig.style.width = L + "px"; this.rig.style.height = L * 200 / 380 + "px"; this.rig.style.transformOrigin = "44.7% 50%"; this.half = L * .222; this.nose = L * .425;
    this.words(); this.run("land", this.a, function (g, u) { g.uniform1f(u.F, this.melt > 3 || this.gone ? 0 : 1); });
  };
  Zone.prototype.words = function () {
    var box = this.el.getBoundingClientRect(), R = new Float32Array(80), X = new Float32Array(20), G = new Float32Array(16), n = 0, sx = this.W / box.width; this.rects = [];
    this.el.querySelectorAll("[data-clear]").forEach(function (e) { if (n >= 20) return; var r = e.getBoundingClientRect(), i = n * 4; R[i] = (r.left + r.width / 2 - box.left) * sx; R[i + 1] = (r.top + r.height / 2 - box.top) * sx; R[i + 2] = r.width / 2; R[i + 3] = r.height / 2; X[n++] = +e.dataset.clear || 12; this.rects.push(R.slice(i, i + 4)); }, this);
    this.el.querySelectorAll("[data-photo]").forEach(function (e, i) { if (i > 3) return; var r = e.getBoundingClientRect(); G.set([r.left + r.width / 2 - box.left, r.top - box.top + (r.height - e.offsetHeight) / 2, r.width / 2, 1], i * 4); });
    this.run("base", this.basis, function (g, u) { if (u.G) g.uniform4fv(u.G, G); g.uniform4fv(u.R, R); g.uniform1fv(u.X, X); g.uniform1i(u.C, n); g.uniform1i(u.K, this.kind); });
  };
  Zone.prototype.run = function (name, to, set) {
    var gl = this.gl, p = this.pr[name]; gl.useProgram(p.p); gl.bindFramebuffer(gl.FRAMEBUFFER, to ? to.f : null); gl.viewport(0, 0, to ? this.sw : this.canvas.width, to ? this.sh : this.canvas.height); gl.bindBuffer(gl.ARRAY_BUFFER, this.tri); gl.vertexAttribPointer(0, 2, gl.FLOAT, false, 0, 0);
    gl.disable(gl.BLEND); [["H", this.a], ["B", this.basis], ["N", { t: this.noise }]].forEach(function (x, i) { if (p.u[x[0]] === undefined || to && x[1] === to) return; gl.activeTexture(gl.TEXTURE0 + i); gl.bindTexture(gl.TEXTURE_2D, x[1].t); gl.uniform1i(p.u[x[0]], i); });
    if (p.u.Z) gl.uniform2f(p.u.Z, this.W, this.H); if (p.u.S) gl.uniform2f(p.u.S, this.sw, this.sh); if (set) set.call(this, gl, p.u); gl.drawArrays(gl.TRIANGLES, 0, 3);
  };
  Zone.prototype.swap = function () { var t = this.a; this.a = this.b; this.b = t; };
  // the first drive: across the words, round, and park
  Zone.prototype.tour = function () {
    var W = this.W, H = this.H, t = this.truck, r = this.rects, y; if (this.kind === 0) { var c = r[0] || [W * .3, H * .5, 200, 80]; y = c[1] + c[3] * .3; t.x = -this.len; t.y = y; t.a = 0; this.path = W < 760 ? [[W * .62, y], [W * .9, y - H * .2], [W * .55, H * .13], [W * .3, H * .13]] : [[Math.min(W * .5, c[0] + c[2]), y], [W * .72, y + H * .03], [W * .88, y - H * .16], [W * .74, H * .2], [W * .6, H * .24]]; }
    else if (this.kind === 1) { var f = this.el.querySelectorAll("[data-photo]"), z = this.el.getBoundingClientRect(), g = f[0].getBoundingClientRect(); y = g.top - z.top + g.height * .5; t.x = -this.len; t.y = y; t.a = 0; this.path = W < 1000 ? [[W + this.len * 1.6, y]] : [[g.right - z.left - 40, y - 10], [W - this.len * .55, y + g.height * .3], [W * .8, y + g.height * .62 + 60]]; }
    else { t.x = W + this.len; t.y = Math.min(90, H * .08); t.a = Math.PI; this.path = W < 1300 ? [[-this.len * 1.6, t.y]] : [[W * .5, Math.min(80, H * .08)], [this.len * .8, 110], [this.len * .7, H * .35]]; if (W < 1300) t.y = 34; }
  };
  Zone.prototype.drive = function (dt) {
    var t = this.truck, L = this.len, to = this.goal, top = Math.max(430, Math.min(1050, this.W * .62)); if (!to && this.path) { to = this.path[0]; if (Math.hypot(to[0] - t.x, to[1] - t.y) < L * .75) { this.path.shift(); if (!this.path.length) this.path = null; } }
    this.was = t.a; var want = 0, bx = t.x + Math.cos(t.a) * this.nose, by = t.y + Math.sin(t.a) * this.nose;
    if (to) {
      var dx = to[0] - t.x, dy = to[1] - t.y, d = Math.hypot(dx, dy), turn = Math.atan2(dy, dx) - t.a; while (turn > Math.PI) turn -= 2 * Math.PI; while (turn < -Math.PI) turn += 2 * Math.PI; var stop = this.goal ? L * .56 : 0;
      if (d > stop) { want = Math.min(top, (d - stop) * 4.2 + 40) * (1 - .62 * Math.min(1, Math.abs(turn) / 2)); t.a += Math.max(-1, Math.min(1, turn * 2.2)) * Math.min(1, t.v / 190) * 4.6 * dt; }
    }
    t.v += (want - t.v) * Math.min(1, dt * (want > t.v ? 5.5 : 9)); if (t.v < 4 && !want) t.v = 0; t.x += Math.cos(t.a) * t.v * dt; t.y += Math.sin(t.a) * t.v * dt;
    var nx = t.x + Math.cos(t.a) * this.nose, ny = t.y + Math.sin(t.a) * this.nose, moved = Math.hypot(nx - bx, ny - by), deep = 0;
    if (moved > .15) {
      // short steps, so that bends come out round however slow the machine is
      var steps = Math.max(1, Math.min(9, Math.ceil(moved / 9))), a0 = this.was === undefined ? t.a : this.was, da = t.a - a0; for (var m = 0; m < steps; m++) { var f0 = m / steps, f1 = (m + 1) / steps, am = a0 + da * f1; this.run("plow", this.b, function (g, u) { g.uniform2f(u.A, bx + (nx - bx) * f0, by + (ny - by) * f0); g.uniform2f(u.P, bx + (nx - bx) * f1, by + (ny - by) * f1); g.uniform2f(u.D, Math.cos(am), Math.sin(am)); g.uniform1f(u.W, this.half); g.uniform1f(u.U, da / steps); }); this.swap(); } deep = this.depth(nx + Math.cos(t.a) * 14, ny + Math.sin(t.a) * 14);
      this.bow += (Math.min(1, deep * 1.15) * Math.min(1, t.v / 260) - this.bow) * Math.min(1, dt * 9); this.mark(nx, ny);
      var k = Math.min(5, Math.round(deep * t.v * dt * .45)); for (var i = 0; i < k && this.dots.length < 260; i++) { var s = Math.random() < .6 ? 1 : -1, w = this.half * (.7 + Math.random() * .4) * s, sp = 60 + Math.random() * 210; this.dots.push({ x: nx - Math.sin(t.a) * w, y: ny + Math.cos(t.a) * w, vx: Math.cos(t.a) * t.v * (.25 + .5 * Math.random()) - Math.sin(t.a) * sp * s, vy: Math.sin(t.a) * t.v * (.25 + .5 * Math.random()) + Math.cos(t.a) * sp * s, r: 2 + Math.random() * Math.random() * 11, t: 0, l: .3 + Math.random() * .6 }); }
    } else this.bow *= Math.max(0, 1 - dt * 5);
    for (var j = this.dots.length - 1; j >= 0; j--) { var q = this.dots[j]; q.t += dt; if (q.t > q.l) { this.dots.splice(j, 1); continue; } q.x += q.vx * dt; q.y += q.vy * dt; var f = Math.exp(-3.4 * dt); q.vx *= f; q.vy *= f; }
    return t.v > 0 || this.bow > .02 || this.dots.length > 0 || !!this.path;
  };
  // a coarse copy of the snow for the wheels: enough to know when there is something to throw
  Zone.prototype.depth = function (x, y) { if (x < 0 || y < 0 || x > this.W || y > this.H) return 0; for (var i = 0; i < this.rects.length; i++) { var r = this.rects[i]; if (Math.abs(x - r[0]) < r[2] && Math.abs(y - r[1]) < r[3]) return .1; } var k = (x >> 5) + "," + (y >> 5), c = this.cut && this.cut[k]; if (c && performance.now() - c > 260) return .04; return Math.max(.12, .75 - this.melt * .07); };
  Zone.prototype.mark = function (x, y) { var c = this.cut || (this.cut = {}), k = (x >> 5) + "," + (y >> 5); if (!c[k]) c[k] = performance.now(); };
  Zone.prototype.frame = function (now) {
    var raw = this.then ? now - this.then : 16, dt = Math.min(.09, this.then ? (now - this.then) / 1000 : .016), t = this.truck, busy; this.then = now; this.pace(raw); this.age = (this.age || 0) + dt; busy = this.drive(dt);
    var rest = this.kind === 0 ? 1.5 : 1.1, fast = this.gone ? 1.1 : this.kind === 0 ? .15 : .12;
    if (this.age > rest && this.melt < 16 || this.gone && this.melt < 30) { this.melt += dt * (this.gone ? 9 : 1); this.run("melt", this.b, function (g, u) { g.uniform4f(u.T, dt * fast, dt * .02, this.gone ? 1 : 0, 0); }); this.swap(); busy = true; }
    this.run("show", null, function (g, u) { g.uniform1f(u.Q, this.Q); g.uniform4f(u.W, t.x + Math.cos(t.a) * this.nose, t.y + Math.sin(t.a) * this.nose, Math.cos(t.a), Math.sin(t.a)); g.uniform3f(u.V, this.bow, this.half, this.age * 90); });
    if (this.dots.length) { var gl = this.gl, p = this.pr.dot, d = new Float32Array(this.dots.length * 4); this.dots.forEach(function (q, i) { var k = q.t / q.l; d[i * 4] = q.x; d[i * 4 + 1] = q.y - Math.sin(k * 3.14) * 9; d[i * 4 + 2] = q.r * (1 + .5 * Math.sin(k * 3.14)); d[i * 4 + 3] = 1 - k * k; }); gl.useProgram(p.p); gl.uniform2f(p.u.Z, this.W, this.H); gl.uniform1f(p.u.Q, this.Q); gl.bindBuffer(gl.ARRAY_BUFFER, this.dotb); gl.bufferData(gl.ARRAY_BUFFER, d, gl.DYNAMIC_DRAW); gl.vertexAttribPointer(0, 4, gl.FLOAT, false, 0, 0); gl.enable(gl.BLEND); gl.blendFunc(gl.ONE, gl.ONE_MINUS_SRC_ALPHA); gl.drawArrays(gl.POINTS, 0, this.dots.length); }
    var sh = t.v > 0 ? Math.sin(this.age * 41) * .5 * Math.min(1, t.v / 300) : 0, L = this.len; this.rig.style.visibility = this.gone ? "hidden" : "visible"; this.rig.style.transform = "translate(" + (t.x - L * .447).toFixed(1) + "px," + (t.y - L * 100 / 380 + sh).toFixed(1) + "px) rotate(" + t.a.toFixed(4) + "rad)";
    var c = Math.cos(-t.a), s = Math.sin(-t.a), ox = L * .035, oy = L * .05; this.cast.style.transform = "translate(" + (ox * c - oy * s).toFixed(1) + "px," + (ox * s + oy * c).toFixed(1) + "px)"; return busy;
  };
  // A machine that cannot keep up gets a coarser picture first, and then no snow. A beautiful page that stutters is not beautiful.
  Zone.prototype.pace = function (ms) { if (KEEP || ms > 700) return; this.slow = (this.slow || 16) * .94 + ms * .06; this.shown = (this.shown || 0) + 1; if (this.shown < 45 || this.slow < 34) return; this.shown = 0; if (this.Q > .62) { this.Q *= .66; this.canvas.width = Math.round(this.W * this.Q); this.canvas.height = Math.round(this.H * this.Q); this.slow = 24; } else this.kill(); };
  Zone.prototype.kill = function () { this.dead = true; if (this.canvas) this.canvas.remove(); if (this.rig) this.rig.remove(); };

  // ---------------------------------------------------------------- one clock for all of them, stopped while nothing moves
  var ticking = false; function wake() { if (!ticking && !off) { ticking = true; requestAnimationFrame(tick); } }
  function tick(now) { var busy = false; ZONES.forEach(function (z) { if (z.seen && z.near && !z.dead) { if (z.frame(now)) busy = true; else z.then = 0; } }); if (busy && !document.hidden) requestAnimationFrame(tick); else { ticking = false; ZONES.forEach(function (z) { z.then = 0; }); } }

  function begin() {
    ZONES = Array.prototype.map.call(document.querySelectorAll("[data-snow]"), function (e) { return new Zone(e); });
    var early = new IntersectionObserver(function (es) { es.forEach(function (e) { var z = ZONES.find(function (q) { return q.el === e.target; }); if (e.isIntersecting && !z.canvas && !z.dead) { if (!z.make()) z.kill(); else { z.run("show", null, function (g, u) { g.uniform1f(u.Q, z.Q); g.uniform4f(u.W, -999, -999, 1, 0); g.uniform3f(u.V, 0, z.half, 0); }); } } }); }, { rootMargin: "60% 0px" });
    var here = new IntersectionObserver(function (es) { es.forEach(function (e) { var z = ZONES.find(function (q) { return q.el === e.target; }); z.near = e.isIntersecting; if (z.near && !z.seen && e.intersectionRect.height > Math.min(260, innerHeight * .3) && z.canvas && !z.dead) { z.seen = true; z.words(); z.tour(); } if (z.near) wake(); }); }, { threshold: [0, .08, .16, .3, .5, .7] });
    ZONES.forEach(function (z) { early.observe(z.el); here.observe(z.el); });
    if (window.ResizeObserver) { var late, ro = new ResizeObserver(function () { clearTimeout(late); late = setTimeout(function () { ZONES.forEach(function (z) { if (z.canvas && !z.dead && (Math.abs(z.W - z.el.clientWidth) > 1 || Math.abs(z.H - z.el.clientHeight) > 90)) { z.size(); z.truck.x = Math.min(z.truck.x, z.W * .8); } }); wake(); }, 160); }); ZONES.forEach(function (z) { ro.observe(z.el); }); }
    if (document.fonts && document.fonts.ready) document.fonts.ready.then(function () { ZONES.forEach(function (z) { if (z.canvas && !z.dead) z.words(); }); });
    // The lorry goes where the pointer goes, unless the pointer is on something you could click: then it waits, so it never parks on a button.
    function point(e) {
      if (off) return; var hot = e.target && e.target.closest && e.target.closest("a,button,summary,input,label"); ZONES.forEach(function (z) {
        if (!z.seen || z.dead) return; if (!z.near) { z.goal = null; return; } var r = z.el.getBoundingClientRect(), x = e.clientX - r.left, y = e.clientY - r.top;
        if (x >= 0 && y >= 0 && x <= r.width && y <= r.height) { if (!hot) { z.goal = [x, y]; z.path = null; } wake(); } else z.goal = null;
      });
    }
    addEventListener("pointermove", point, { passive: true }); addEventListener("pointerdown", point, { passive: true }); document.addEventListener("visibilitychange", function () { if (!document.hidden) wake(); });
    var y0 = scrollY; addEventListener("scroll", function () { var d = scrollY - y0; y0 = scrollY; ZONES.forEach(function (z) { if (z.goal && Math.abs(d) > 2) z.goal = null; }); }, { passive: true });
  }

  window.Snow = {
    possible: !calm.matches && !!window.WebGL2RenderingContext && !!window.IntersectionObserver, start: begin,
    stop: function () { ZONES.forEach(function (z) { z.gone = true; z.melt = Math.min(z.melt, 4); z.path = z.goal = null; }); wake(); setTimeout(function () { off = true; ZONES.forEach(function (z) { if (z.canvas) z.canvas.style.display = "none"; }); }, 2600); },
    again: function () { off = false; ZONES.forEach(function (z) { if (z.dead) return; z.gone = false; z.melt = z.age = 0; z.cut = null; z.seen = false; if (z.canvas) { z.canvas.style.display = ""; z.run("land", z.a, function (g, u) { g.uniform1f(u.F, 1); }); if (z.near) { z.seen = true; z.tour(); } } }); wake(); },
    zones: function () { return ZONES; }
  };
})();
