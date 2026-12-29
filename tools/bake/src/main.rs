//! Bakes Bloodshot models (build/models/*.bsm) into what the game reads (unity/Assets/Resources/Models/*.bytes).
//!   bake <MATERIALS.md> <out dir> <file.bsm>...
//! Welds, turns right-handed into Unity's left-handed (X negated), bakes ambient occlusion into every corner by casting
//! rays, folds each part's material into its corners and merges all parts of a node into one mesh. No dependencies.
mod far;
use std::collections::HashMap;
use std::sync::atomic::{AtomicUsize, Ordering};

type V = [f32; 3];
fn add(a: V, b: V) -> V { [a[0] + b[0], a[1] + b[1], a[2] + b[2]] }
fn sub(a: V, b: V) -> V { [a[0] - b[0], a[1] - b[1], a[2] - b[2]] }
fn mul(a: V, k: f32) -> V { [a[0] * k, a[1] * k, a[2] * k] }
fn dot(a: V, b: V) -> f32 { a[0] * b[0] + a[1] * b[1] + a[2] * b[2] }
fn cross(a: V, b: V) -> V { [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]] }
fn len(a: V) -> f32 { dot(a, a).sqrt() }
fn unit(a: V) -> V { let l = len(a); if l < 1e-12 { [0.0, 1.0, 0.0] } else { mul(a, 1.0 / l) } }

// ---------------------------------------------------------------- materials
#[derive(Clone, Copy)]
struct Mat { layer: u8, rgb: [u8; 3], smooth: f32, metal: f32, glow: f32, strength: f32 }
const PINK: Mat = Mat { layer: 16, rgb: [255, 0, 220], smooth: 0.3, metal: 0.0, glow: 0.4, strength: 1.0 };

/// Rows of the table: | a / b / c (note) | layer | RRGGBB / RRGGBB / RRGGBB | smooth | metal | glow | strength? |
fn materials(text: &str) -> HashMap<String, Mat> {
    let mut o = HashMap::new();
    for line in text.lines() {
        let l = line.trim();
        if !l.starts_with('|') { continue }
        let c: Vec<&str> = l.trim_matches('|').split('|').map(|s| s.trim()).collect();
        if c.len() < 6 { continue }
        let Ok(layer) = c[1].parse::<u8>() else { continue };
        let num = |i: usize, d: f32| c.get(i).and_then(|s| s.parse::<f32>().ok()).unwrap_or(d);
        let cols: Vec<[u8; 3]> = c[2].split('/').filter_map(|s| u32::from_str_radix(s.trim().trim_start_matches('#').split_whitespace().next()?, 16).ok()).map(|v| [(v >> 16) as u8, (v >> 8) as u8, v as u8]).collect();
        // notes in brackets go first: they may hold anything
        let mut names = String::new(); let mut depth = 0;
        for ch in c[0].chars() { match ch { '(' => depth += 1, ')' => depth -= 1, '`' => {}, _ if depth == 0 => names.push(ch), _ => {} } }
        for (i, n) in names.split('/').map(|s| s.trim()).filter(|s| !s.is_empty()).enumerate() {
            let Some(rgb) = cols.get(i).or(cols.last()) else { continue };
            o.insert(n.to_string(), Mat { layer, rgb: *rgb, smooth: num(3, 0.3), metal: num(4, 0.0), glow: num(5, 0.0), strength: num(6, 1.0) });
        }
    }
    o
}

// ---------------------------------------------------------------- reading
struct Part { node: String, mat: String, pos: Vec<V>, nrm: Vec<V>, dye: Vec<u32>, idx: Vec<u32> }
struct Rd<'a> { b: &'a [u8], i: usize }
impl<'a> Rd<'a> {
    fn u32(&mut self) -> Result<u32, String> { let s = self.b.get(self.i..self.i + 4).ok_or("file ends too soon")?; self.i += 4; Ok(u32::from_le_bytes([s[0], s[1], s[2], s[3]])) }
    fn f32(&mut self) -> Result<f32, String> { Ok(f32::from_bits(self.u32()?)) }
    fn str(&mut self) -> Result<String, String> { let n = self.u32()? as usize; let s = self.b.get(self.i..self.i + n).ok_or("file ends too soon")?; self.i += n; Ok(String::from_utf8_lossy(s).into_owned()) }
}
fn read(b: &[u8]) -> Result<Vec<Part>, String> {
    let mut r = Rd { b, i: 0 };
    if r.str()? != "BSM2" { return Err("not a BSM2 file".into()) }
    let n = r.u32()?; let mut o = vec![];
    for _ in 0..n {
        let node = r.str()?; let mat = r.str()?; let vc = r.u32()? as usize;
        let (mut pos, mut nrm, mut dye) = (Vec::with_capacity(vc), Vec::with_capacity(vc), Vec::with_capacity(vc));
        for _ in 0..vc { let mut f = [0f32; 6]; for k in &mut f { *k = r.f32()? } pos.push([f[0], f[1], f[2]]); nrm.push([f[3], f[4], f[5]]); dye.push(r.u32()?) }
        let ic = r.u32()? as usize; let mut idx = Vec::with_capacity(ic); for _ in 0..ic { idx.push(r.u32()?) }
        if idx.iter().any(|&i| i as usize >= vc) { return Err(format!("part {node}/{mat} points outside its corners")) }
        o.push(Part { node, mat, pos, nrm, dye, idx });
    }
    Ok(o)
}

/// Triangles with a corner that is not a number, or that flew off to the moon, are left out. Far away means four times the size of where most of it is.
fn tidy(parts: &mut [Part]) -> usize {
    let mut lo = [0f32; 3]; let mut hi = [0f32; 3];
    for k in 0..3 { let mut c: Vec<f32> = parts.iter().flat_map(|p| p.pos.iter().map(move |q| q[k])).filter(|x| x.is_finite()).collect(); if c.is_empty() { return 0 } c.sort_unstable_by(f32::total_cmp); lo[k] = c[c.len() / 20]; hi[k] = c[c.len() - 1 - c.len() / 20] }
    let r = (0..3).map(|k| hi[k] - lo[k]).fold(0.05, f32::max) * 4.0; let mut n = 0;
    for p in parts { let ok = |i: u32| { let q = p.pos[i as usize]; (0..3).all(|k| q[k] >= lo[k] - r && q[k] <= hi[k] + r) }; let was = p.idx.len(); let idx: Vec<u32> = p.idx.chunks_exact(3).filter(|t| t.iter().all(|&i| ok(i))).flatten().copied().collect(); n += (was - idx.len()) / 3;
        let home = idx.first().map_or([0.0; 3], |&i| p.pos[i as usize]); let bad: Vec<usize> = (0..p.pos.len()).filter(|&i| !ok(i as u32)).collect(); for i in bad { p.pos[i] = home } p.idx = idx }
    n
}

// ---------------------------------------------------------------- BVH
struct Tri { a: V, e1: V, e2: V }
#[derive(Clone, Copy)]
struct Nd { lo: V, hi: V, first: u32, count: u32 } // count 0: children at first, first + 1
struct Bvh { n: Vec<Nd>, t: Vec<Tri> }
fn bvh(tris: Vec<[V; 3]>) -> Bvh {
    let cen: Vec<V> = tris.iter().map(|t| mul(add(add(t[0], t[1]), t[2]), 1.0 / 3.0)).collect();
    let mut ord: Vec<u32> = (0..tris.len() as u32).collect();
    let mut n = vec![Nd { lo: [0.0; 3], hi: [0.0; 3], first: 0, count: tris.len() as u32 }];
    let mut todo = vec![0usize];
    while let Some(i) = todo.pop() {
        let (f, c) = (n[i].first as usize, n[i].count as usize);
        let (mut lo, mut hi, mut cl, mut ch) = ([f32::MAX; 3], [f32::MIN; 3], [f32::MAX; 3], [f32::MIN; 3]);
        for &t in &ord[f..f + c] { for p in &tris[t as usize] { for k in 0..3 { lo[k] = lo[k].min(p[k]); hi[k] = hi[k].max(p[k]) } } for k in 0..3 { cl[k] = cl[k].min(cen[t as usize][k]); ch[k] = ch[k].max(cen[t as usize][k]) } }
        n[i].lo = lo; n[i].hi = hi;
        if c <= 4 { continue }
        // binned surface-area split on the longest axis of the centres
        let mut ax = 0; for k in 1..3 { if ch[k] - cl[k] > ch[ax] - cl[ax] { ax = k } }
        let ext = ch[ax] - cl[ax]; if ext < 1e-9 { continue }
        const B: usize = 12; let bin = |t: u32| (((cen[t as usize][ax] - cl[ax]) / ext * B as f32) as usize).min(B - 1);
        let mut bb = [([f32::MAX; 3], [f32::MIN; 3], 0usize); B];
        for &t in &ord[f..f + c] { let b = &mut bb[bin(t)]; b.2 += 1; for p in &tris[t as usize] { for k in 0..3 { b.0[k] = b.0[k].min(p[k]); b.1[k] = b.1[k].max(p[k]) } } }
        let area = |l: V, h: V| { let d = sub(h, l); if d[0] < 0.0 { 0.0 } else { d[0] * d[1] + d[1] * d[2] + d[2] * d[0] } };
        let grow = |a: &mut (V, V, usize), b: &(V, V, usize)| { for k in 0..3 { a.0[k] = a.0[k].min(b.0[k]); a.1[k] = a.1[k].max(b.1[k]) } a.2 += b.2 };
        let e = ([f32::MAX; 3], [f32::MIN; 3], 0usize); let mut right = [e; B]; let mut acc = e;
        for k in (0..B).rev() { grow(&mut acc, &bb[k]); right[k] = acc }
        let (mut best, mut cut) = (f32::MAX, 0); acc = e;
        for k in 0..B - 1 { grow(&mut acc, &bb[k]); if acc.2 == 0 || right[k + 1].2 == 0 { continue } let cost = area(acc.0, acc.1) * acc.2 as f32 + area(right[k + 1].0, right[k + 1].1) * right[k + 1].2 as f32; if cost < best { best = cost; cut = k + 1 } }
        if cut == 0 { continue }
        let s = &mut ord[f..f + c]; let mut m = 0; for k in 0..c { if bin(s[k]) < cut { s.swap(k, m); m += 1 } }
        if m == 0 || m == c { continue }
        let l = n.len() as u32; n[i].first = l; n[i].count = 0;
        n.push(Nd { lo, hi, first: f as u32, count: m as u32 }); n.push(Nd { lo, hi, first: (f + m) as u32, count: (c - m) as u32 });
        todo.push(l as usize); todo.push(l as usize + 1);
    }
    let t = ord.iter().map(|&i| { let t = &tris[i as usize]; Tri { a: t[0], e1: sub(t[1], t[0]), e2: sub(t[2], t[0]) } }).collect();
    Bvh { n, t }
}
impl Bvh {
    /// Distance to the first thing hit within `far` and whether its back was hit, or none.
    fn hit(&self, o: V, d: V, far: f32) -> Option<f32> {
        if self.t.is_empty() { return None }
        let inv = [1.0 / d[0], 1.0 / d[1], 1.0 / d[2]]; let mut best = far; let mut any = false;
        let mut st = [0u32; 64]; let mut sp = 1;
        while sp > 0 {
            sp -= 1; let n = &self.n[st[sp] as usize];
            let (mut a, mut b) = (0.0f32, best);
            for k in 0..3 { let x = (n.lo[k] - o[k]) * inv[k]; let y = (n.hi[k] - o[k]) * inv[k]; a = a.max(x.min(y)); b = b.min(x.max(y)) }
            if a > b { continue }
            if n.count == 0 { if sp + 2 <= 64 { st[sp] = n.first; st[sp + 1] = n.first + 1; sp += 2 } continue }
            for t in &self.t[n.first as usize..(n.first + n.count) as usize] {
                let p = cross(d, t.e2); let det = dot(t.e1, p); if det.abs() < 1e-12 { continue }
                let f = 1.0 / det; let s = sub(o, t.a); let u = f * dot(s, p); if !(0.0..=1.0).contains(&u) { continue }
                let q = cross(s, t.e1); let v = f * dot(d, q); if v < 0.0 || u + v > 1.0 { continue }
                let h = f * dot(t.e2, q); if h > 1e-5 && h < best { best = h; any = true }
            }
        }
        if any { Some(best) } else { None }
    }
}

// ---------------------------------------------------------------- baking
const RAYS: usize = 96;
/// Even directions round +Z, closer together near the axis (cosine).
fn rays() -> Vec<V> { (0..RAYS).map(|i| { let u = (i as f32 + 0.5) / RAYS as f32; let a = i as f32 * 2.399_963_2; let r = u.sqrt(); [r * a.cos(), r * a.sin(), (1.0 - u).sqrt()] }).collect() }

struct Node { name: String, pos: Vec<V>, nrm: Vec<V>, idx: Vec<u32>, col: Vec<[u8; 8]>, occ: Vec<u8> }
fn apart(n: &str) -> bool { n == "snow" || n == "leaf" }

fn bake(name: &str, parts: Vec<Part>, mats: &HashMap<String, Mat>) -> Result<(Vec<Node>, String), String> {
    let mut nodes: Vec<Node> = vec![]; let mut seen: Vec<HashMap<[i32; 11], u32>> = vec![]; let mut lost: Vec<String> = vec![]; let mut parts = parts; let odd = tidy(&mut parts);
    for p in &parts {
        if p.idx.is_empty() { continue }
        let m = *mats.get(&p.mat).unwrap_or_else(|| { if !lost.contains(&p.mat) { lost.push(p.mat.clone()) } &PINK });
        let k = nodes.iter().position(|n| n.name == p.node).unwrap_or_else(|| { nodes.push(Node { name: p.node.clone(), pos: vec![], nrm: vec![], idx: vec![], col: vec![], occ: vec![] }); seen.push(HashMap::new()); nodes.len() - 1 });
        let (n, s) = (&mut nodes[k], &mut seen[k]); let mut map = vec![u32::MAX; p.pos.len()];
        for t in p.idx.chunks_exact(3) {
            let mut o = [0u32; 3];
            for (c, &i) in t.iter().enumerate() {
                let i = i as usize; let q = p.pos[i];
                if map[i] == u32::MAX {
                    let pos = [-q[0], q[1], q[2]]; let nn = unit(p.nrm[i]); let nrm = if nn.iter().all(|v| v.is_finite()) { [-nn[0], nn[1], nn[2]] } else { [0.0, 1.0, 0.0] };
                    let d = p.dye[i]; let a = (d >> 24) as f32 / 255.0; let dc = [(d >> 16) as u8, (d >> 8) as u8, d as u8]; let mut col = [0u8; 8];
                    for k in 0..3 { col[k] = (m.rgb[k] as f32 + (dc[k] as f32 - m.rgb[k] as f32) * a).round().clamp(0.0, 255.0) as u8 }
                    let b = |x: f32| (x * 255.0).round().clamp(0.0, 255.0) as u8;
                    col[3] = b(m.glow); col[4] = m.layer; col[5] = b(m.strength); col[6] = b(m.smooth); col[7] = b(m.metal);
                    let r = |x: f32, k: f32| (x * k).round() as i32;
                    let key = [r(pos[0], 5000.0), r(pos[1], 5000.0), r(pos[2], 5000.0), r(nrm[0], 60.0), r(nrm[1], 60.0), r(nrm[2], 60.0), i32::from_le_bytes([col[0], col[1], col[2], col[3]]), i32::from_le_bytes([col[4], col[5], col[6], col[7]]), 0, 0, 0];
                    map[i] = *s.entry(key).or_insert_with(|| { n.pos.push(pos); n.nrm.push(nrm); n.col.push(col); n.pos.len() as u32 - 1 });
                }
                o[c] = map[i];
            }
            if o[0] == o[1] || o[1] == o[2] || o[2] == o[0] { continue }
            n.idx.extend([o[0], o[2], o[1]]); // mirrored, so wound the other way
        }
    }
    nodes.retain(|n| !n.idx.is_empty());
    if nodes.is_empty() { return Err("there is nothing in it".into()) }
    let (mut lo, mut hi) = ([f32::MAX; 3], [f32::MIN; 3]);
    for n in &nodes { for p in &n.pos { for k in 0..3 { lo[k] = lo[k].min(p[k]); hi[k] = hi[k].max(p[k]) } } }
    let size = sub(hi, lo); let big = size[0].max(size[1]).max(size[2]); let far = (big * 0.3).min(1.5).max(0.02);
    let tris = |n: &Node| n.idx.chunks_exact(3).map(|t| [n.pos[t[0] as usize], n.pos[t[1] as usize], n.pos[t[2] as usize]]).collect::<Vec<_>>();
    let whole = bvh(nodes.iter().filter(|n| !apart(&n.name)).flat_map(|n| tris(n)).collect());
    let alone: Vec<Option<Bvh>> = nodes.iter().map(|n| if apart(&n.name) { Some(bvh(tris(n))) } else { None }).collect();
    let dirs = rays(); let floor = if lo[1] < 0.0 { 0.0 } else { lo[1] - 0.0005 }; let ground = lo[1].abs() < big * 0.12 + 0.05; // things that hang or spin have no ground; roots and footings go below it
    let jobs: Vec<(usize, usize)> = nodes.iter().enumerate().flat_map(|(k, n)| (0..n.pos.len()).step_by(512).map(move |i| (k, i))).collect();
    let next = AtomicUsize::new(0); let cores = std::thread::available_parallelism().map(|n| n.get()).unwrap_or(4).min(8);
    // Nodes drawn round their own joint lie inside each other: whatever comes out black all over is done again on its own.
    let mut alone = alone; let mut buried = vec![];
    for round in 0..2 {
    let jobs: Vec<(usize, usize)> = jobs.iter().copied().filter(|j| round == 0 || buried.contains(&j.0)).collect(); if jobs.is_empty() { break }
    next.store(0, Ordering::Relaxed);
    let done: Vec<Vec<(usize, usize, Vec<u8>)>> = std::thread::scope(|s| {
        let hs: Vec<_> = (0..cores).map(|_| s.spawn(|| {
            let mut o = vec![];
            loop {
                let j = next.fetch_add(1, Ordering::Relaxed); if j >= jobs.len() { return o }
                let (k, i0) = jobs[j]; let n = &nodes[k]; let b = alone[k].as_ref().unwrap_or(&whole); let leaf = n.name == "leaf"; let mut out = Vec::with_capacity(512);
                for i in i0..(i0 + 512).min(n.pos.len()) {
                    let nn = n.nrm[i]; let o = add(n.pos[i], mul(nn, (big * 0.0006).clamp(0.0008, 0.006)));
                    let up = if nn[1].abs() < 0.9 { [0.0, 1.0, 0.0] } else { [1.0, 0.0, 0.0] }; let x = unit(cross(up, nn)); let y = cross(nn, x);
                    // the pattern is turned by a number that goes with the place, so that there are no bands
                    let h = (n.pos[i][0] * 127.1 + n.pos[i][1] * 311.7 + n.pos[i][2] * 74.7).sin() * 43758.547; let (sa, ca) = ((h - h.floor()) * 6.2831853).sin_cos();
                    let mut dark = 0.0f32;
                    for d in &dirs {
                        let (dx, dy) = (d[0] * ca - d[1] * sa, d[0] * sa + d[1] * ca); let w = add(add(mul(x, dx), mul(y, dy)), mul(nn, d[2]));
                        let mut t = b.hit(o, w, far).unwrap_or(far); let mut k = if leaf { 0.55 } else { 1.0 };
                        if ground && w[1] < -1e-4 { let g = (floor - o[1]) / w[1]; if g < t { t = g.max(0.0); k = 0.75 } } // snow gives some light back
                        if t < far { let q = 1.0 - t / far; dark += q.powf(0.8) * k }
                    }
                    let a = (dark / RAYS as f32).clamp(0.0, 1.0); out.push((a * 127.0).round() as u8);
                }
                o.push((k, i0, out));
            }
        })).collect();
        hs.into_iter().map(|h| h.join().unwrap()).collect()
    });
    for n in &mut nodes { if n.occ.is_empty() { n.occ = vec![0; n.pos.len()] } }
    for (k, i, v) in done.into_iter().flatten() { nodes[k].occ[i..i + v.len()].copy_from_slice(&v) }
    if round == 0 && nodes.len() > 1 { for k in 0..nodes.len() { let n = &nodes[k]; if alone[k].is_none() && n.occ.iter().map(|&x| x as f32).sum::<f32>() / n.occ.len() as f32 > 0.72 * 127.0 { buried.push(k) } } for &k in &buried { alone[k] = Some(bvh(tris(&nodes[k]))) } }
    }

    let mut line = String::new(); let mut total = 0;
    for n in &nodes { let t = n.idx.len() / 3; total += t; line += &format!(" {}={}({:.0}%)", n.name, t, n.occ.iter().map(|&x| x as f32).sum::<f32>() / n.occ.len() as f32 / 1.27) }
    let mut s = format!("{name:<22} {total:>6} tris  X {:.2}..{:.2}  Y {:.2}..{:.2}  Z {:.2}..{:.2} |{line}", lo[0], hi[0], lo[1], hi[1], lo[2], hi[2]);
    if odd > 0 { s += &format!("\n  !!!! {name}: {odd} triangles with impossible numbers were left out") }
    if !lost.is_empty() { s += &format!("\n  !!!! {name}: UNKNOWN MATERIAL {} (drawn in pink; see models/MATERIALS.md)", lost.join(", ")) }
    Ok((nodes, s))
}

fn pack(nodes: &[Node]) -> Vec<u8> {
    let mut o: Vec<u8> = b"TFM1".to_vec(); 
    o.extend((nodes.len() as i32).to_le_bytes());
    for n in nodes {
        let (mut lo, mut hi) = ([f32::MAX; 3], [f32::MIN; 3]); for p in &n.pos { for k in 0..3 { lo[k] = lo[k].min(p[k]); hi[k] = hi[k].max(p[k]) } }
        let sz = sub(hi, lo);
        o.extend((n.name.len() as i32).to_le_bytes()); o.extend(n.name.as_bytes());
        o.extend((n.pos.len() as i32).to_le_bytes()); o.extend((n.idx.len() as i32).to_le_bytes());
        for v in lo.iter().chain(&sz) { o.extend(v.to_le_bytes()) }
        for i in 0..n.pos.len() {
            for k in 0..3 { let q = if sz[k] < 1e-9 { 0.0 } else { (n.pos[i][k] - lo[k]) / sz[k] * 65535.0 }; o.extend((q.round().clamp(0.0, 65535.0) as u16).to_le_bytes()) }
            o.extend([0, 0]);
            for k in 0..3 { o.push((n.nrm[i][k] * 127.0).round().clamp(-127.0, 127.0) as i8 as u8) }
            o.push(n.occ[i]); o.extend(n.col[i]);
        }
        if n.pos.len() <= 65535 { for &i in &n.idx { o.extend((i as u16).to_le_bytes()) } } else { for &i in &n.idx { o.extend(i.to_le_bytes()) } }
        while o.len() % 4 != 0 { o.push(0) }
    }
    o
}

/// The finished file back into parts, one for each material, with the baked shade multiplied into the colour: to see what the game will get.
fn unpack(b: &[u8]) -> Result<(Vec<Part>, HashMap<String, Mat>), String> {
    let mut r = Rd { b, i: 4 }; let mut parts: Vec<Part> = vec![]; let mut mats = HashMap::new();
    for _ in 0..r.u32()? {
        let node = r.str()?; let vc = r.u32()? as usize; let ic = r.u32()? as usize; let mut bb = [0f32; 6]; for k in &mut bb { *k = r.f32()? }
        let v0 = r.i; r.i += vc * 20; let wide = vc > 65535; let i0 = r.i; r.i += if wide { ic * 4 } else { ic * 2 }; r.i = r.i + 3 & !3; if r.i > b.len() { return Err("file ends too soon".into()) }
        let ix = |k: usize| if wide { u32::from_le_bytes(b[i0 + k * 4..i0 + k * 4 + 4].try_into().unwrap()) } else { u16::from_le_bytes([b[i0 + k * 2], b[i0 + k * 2 + 1]]) as u32 } as usize;
        for t in 0..ic / 3 {
            let c = &b[v0 + ix(t * 3) * 20..][..20]; let key = format!("{},{},{},{}", c[16], c[18], c[19], c[15]);
            mats.entry(key.clone()).or_insert(Mat { layer: c[16], rgb: [c[12], c[13], c[14]], smooth: c[18] as f32 / 255.0, metal: c[19] as f32 / 255.0, glow: c[15] as f32 / 255.0, strength: 1.0 });
            let k = parts.iter().position(|p| p.node == node && p.mat == key).unwrap_or_else(|| { parts.push(Part { node: node.clone(), mat: key.clone(), pos: vec![], nrm: vec![], dye: vec![], idx: vec![] }); parts.len() - 1 }); let p = &mut parts[k];
            for c in [0, 2, 1] {
                let c = &b[v0 + ix(t * 3 + c) * 20..][..20]; let q = |k: usize| bb[k] + bb[3 + k] * u16::from_le_bytes([c[k * 2], c[k * 2 + 1]]) as f32 / 65535.0; let n = |k: usize| c[8 + k] as i8 as f32 / 127.0; let sh = 1.0 - 0.75 * c[11] as f32 / 127.0; let g = |k: usize| (c[12 + k] as f32 * sh.powf(0.4545)) as u32;
                p.idx.push(p.pos.len() as u32); p.pos.push([-q(0), q(1), q(2)]); p.nrm.push([-n(0), n(1), n(2)]); p.dye.push(0xFF000000 | g(0) << 16 | g(1) << 8 | g(2));
            }
        }
    }
    Ok((parts, mats))
}

/// Something simple for models/view.sh to draw: the parts with their materials worked out, colours in linear light.
fn view(parts: &[Part], mats: &HashMap<String, Mat>, show: &str, cam: &[f32]) -> Vec<u8> {
    let (mut only, mut hide): (Vec<&str>, Vec<&str>) = (vec![], vec![]); for w in show.split(',').filter(|w| !w.is_empty()) { if let Some(h) = w.strip_prefix('-') { hide.push(h) } else { only.push(w) } }
    if only.is_empty() && !show.contains("leaf") && parts.iter().any(|p| p.node != "leaf") { hide.push("leaf") }
    let keep: Vec<&Part> = parts.iter().filter(|p| !p.idx.is_empty() && !hide.contains(&p.node.as_str()) && (only.is_empty() || only.contains(&p.node.as_str()))).collect();
    let lin = |c: f32| { let c = c / 255.0; if c <= 0.04045 { c / 12.92 } else { ((c + 0.055) / 1.055).powf(2.4) } };
    let mut o = b"TFV1".to_vec(); for k in 0..8 { o.extend(cam.get(k).copied().unwrap_or(0.0).to_le_bytes()) } o.extend((keep.len() as u32).to_le_bytes());
    for p in keep {
        let m = mats.get(&p.mat).copied().unwrap_or(PINK); o.extend((m.layer as u32).to_le_bytes()); for f in [m.smooth, m.metal, m.glow, lin(m.rgb[0] as f32), lin(m.rgb[1] as f32), lin(m.rgb[2] as f32)] { o.extend(f.to_le_bytes()) }
        o.extend((p.pos.len() as u32).to_le_bytes());
        for i in 0..p.pos.len() { let d = p.dye[i]; let a = (d >> 24) as f32 / 255.0; let c = |k: usize| { let b = m.rgb[k] as f32; lin((b + (((d >> (16 - 8 * k)) & 255) as f32 - b) * a).clamp(0.0, 255.0)) }; let n = unit(p.nrm[i]); for f in p.pos[i].iter().copied().chain(n).chain([c(0), c(1), c(2)]) { o.extend(f.to_le_bytes()) } }
        o.extend((p.idx.len() as u32).to_le_bytes()); for &i in &p.idx { o.extend(i.to_le_bytes()) }
    }
    o
}

fn main() {
    let a: Vec<String> = std::env::args().skip(1).collect();
    if a.len() < 3 { eprintln!("bake <MATERIALS.md> <out dir> <file.bsm>..."); std::process::exit(2) }
    let mats = materials(&std::fs::read_to_string(&a[0]).expect("no materials table")); let mut bad = false; let nofar = std::env::var("NOFAR").unwrap_or_default(); let nofar: Vec<&str> = nofar.split_whitespace().collect(); // these get no far version
    if a[2] == "materials" { let mut k: Vec<_> = mats.iter().collect(); k.sort_by_key(|x| x.0.clone()); for (n, m) in k { println!("{n} {} {:02X}{:02X}{:02X} {} {} {}", m.layer, m.rgb[0], m.rgb[1], m.rgb[2], m.smooth, m.metal, m.glow) } return }
    if a[2] == "view" { // bake <MATERIALS.md> <out file> view <file.bsm> [nodes: a,b or -a,-b] [yaw,pitch,dist,x,y,z,aimed,lit]
        let mut mats = mats; let mut m = std::fs::read(&a[3]).map_err(|e| e.to_string()).and_then(|b| if b.starts_with(b"TFM1") { unpack(&b).map(|(p, m)| { mats = m; p }) } else { read(&b) }).unwrap_or_else(|e| { eprintln!("{}: {e}", a[3]); std::process::exit(1) });
        tidy(&mut m); let cam: Vec<f32> = a.get(5).map_or("", |s| s).split(',').filter_map(|s| s.trim().parse().ok()).collect();
        std::fs::write(&a[1], view(&m, &mats, a.get(4).map_or("", |s| s), &cam)).unwrap(); return
    }
    for f in &a[2..] {
        let p = std::path::Path::new(f); let name = p.file_stem().unwrap().to_string_lossy().into_owned();
        match std::fs::read(p).map_err(|e| e.to_string()).and_then(|b| read(&b)).and_then(|m| bake(&name, m, &mats)) {
            Ok((n, s)) => {
                let mut put = |name: &str, b: Vec<u8>| { let out = format!("{}/{name}.bytes", a[1]); let tmp = format!("{}/.{name}.tmp{}", a[1], std::process::id()); if let Err(e) = std::fs::write(&tmp, &b).and_then(|_| std::fs::rename(&tmp, &out)) { eprintln!("!!!! {name}: {e}"); bad = true } };
                let mut s = s; let mut n = n; let mut total = n.iter().map(|n| n.idx.len() / 3).sum::<usize>();
                if name.ends_with("_far") && total > 1900 { n = far::far(&n, 1600); let was = total; total = n.iter().map(|n| n.idx.len() / 3).sum::<usize>(); let at = s.find('\n').unwrap_or(s.len()); s.insert_str(at, &format!("  | too much for a far one: {was} made {total}")); }
                put(&name, pack(&n));
                if total > 700 && !name.ends_with("_far") && !nofar.contains(&name.as_str()) && !p.with_file_name(format!("{name}_far.bsm")).exists() {
                    let f = far::far(&n, (total / 11).clamp(120, 1500)); put(&format!("{name}_far"), pack(&f)); let note = format!("  | made {name}_far: {}", f.iter().map(|n| n.idx.len() / 3).sum::<usize>()); let at = s.find('\n').unwrap_or(s.len()); s.insert_str(at, &note);
                }
                println!("{s}")
            }
            Err(e) => { eprintln!("!!!! {name}: {e}"); bad = true }
        }
    }
    if bad { std::process::exit(1) }
}
