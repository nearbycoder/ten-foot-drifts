//! Makes a far version of a model that has none of its own: edges are folded away cheapest first (quadric error), corners keep
//! the colour, material and shade they had, and whatever is still too fussy at the end loses its smallest pieces.
use crate::{add, cross, dot, len, mul, sub, unit, Node, V};
use std::cmp::Ordering;
use std::collections::{BinaryHeap, HashMap};

#[derive(Clone, Copy, Default)]
struct Q([f64; 10]);
impl Q {
    fn plane(n: V, p: V, w: f64) -> Q { let (a, b, c) = (n[0] as f64, n[1] as f64, n[2] as f64); let d = -(a * p[0] as f64 + b * p[1] as f64 + c * p[2] as f64); Q([a * a * w, a * b * w, a * c * w, a * d * w, b * b * w, b * c * w, b * d * w, c * c * w, c * d * w, d * d * w]) }
    fn add(&mut self, o: &Q) { for i in 0..10 { self.0[i] += o.0[i] } }
    fn at(&self, p: V) -> f64 { let q = &self.0; let (x, y, z) = (p[0] as f64, p[1] as f64, p[2] as f64); q[0] * x * x + 2.0 * q[1] * x * y + 2.0 * q[2] * x * z + 2.0 * q[3] * x + q[4] * y * y + 2.0 * q[5] * y * z + 2.0 * q[6] * y + q[7] * z * z + 2.0 * q[8] * z + q[9] }
}
struct Fold { cost: f64, u: u32, v: u32, su: u32, sv: u32 }
impl PartialEq for Fold { fn eq(&self, o: &Fold) -> bool { self.cost == o.cost } }
impl Eq for Fold {}
impl PartialOrd for Fold { fn partial_cmp(&self, o: &Fold) -> Option<Ordering> { Some(self.cmp(o)) } }
impl Ord for Fold { fn cmp(&self, o: &Fold) -> Ordering { o.cost.total_cmp(&self.cost) } }

#[derive(Clone)]
struct Tri { v: [u32; 3], from: [u32; 3], node: u16, live: bool }

pub fn far(nodes: &[Node], target: usize) -> Vec<Node> {
    let mut pos: Vec<V> = vec![]; let mut tris: Vec<Tri> = vec![]; let mut ids: HashMap<(usize, [i32; 3]), u32> = HashMap::new();
    for (k, n) in nodes.iter().enumerate() { for t in n.idx.chunks_exact(3) {
        let v = [0, 1, 2].map(|c| { let p = n.pos[t[c] as usize]; *ids.entry((k, [0, 1, 2].map(|a| (p[a] * 2000.0).round() as i32))).or_insert_with(|| { pos.push(p); pos.len() as u32 - 1 }) });
        if v[0] != v[1] && v[1] != v[2] && v[2] != v[0] { tris.push(Tri { v, from: [t[0], t[1], t[2]], node: k as u16, live: true }) }
    } }
    let layer = |t: &Tri| nodes[t.node as usize].col[t.from[0] as usize];
    let normal = |pos: &[V], v: [u32; 3]| cross(sub(pos[v[1] as usize], pos[v[0] as usize]), sub(pos[v[2] as usize], pos[v[0] as usize]));
    let mut q = vec![Q::default(); pos.len()]; let mut of: Vec<Vec<u32>> = vec![vec![]; pos.len()]; let mut edges: HashMap<(u32, u32), (u32, u32)> = HashMap::new();
    for (i, t) in tris.iter().enumerate() {
        let n = normal(&pos, t.v); let a = len(n); let p = Q::plane(unit(n), pos[t.v[0] as usize], a as f64);
        for c in 0..3 { q[t.v[c] as usize].add(&p); of[t.v[c] as usize].push(i as u32); let (a, b) = (t.v[c], t.v[(c + 1) % 3]); let e = edges.entry((a.min(b), a.max(b))).or_insert((0, i as u32)); e.0 += 1; if layer(&tris[e.1 as usize]) != layer(t) { e.0 += 100 } }
    }
    for (&(a, b), &(n, i)) in &edges { if n == 1 || n > 100 { // rims, and where one material meets another, hold their line
        let (pa, pb) = (pos[a as usize], pos[b as usize]); let e = sub(pb, pa); let l = len(e); let s = unit(cross(e, normal(&pos, tris[i as usize].v))); let p = Q::plane(s, pa, (l * l) as f64 * if n == 1 { 1.0 } else { 0.25 }); q[a as usize].add(&p); q[b as usize].add(&p);
    } }
    let mut stamp = vec![0u32; pos.len()]; let mut heap = BinaryHeap::new();
    let push = |heap: &mut BinaryHeap<Fold>, q: &[Q], stamp: &[u32], u: u32, v: u32| { let mut s = q[u as usize]; s.add(&q[v as usize]); let l = sub(pos[u as usize], pos[v as usize]); let tiny = dot(l, l) as f64 * 1e-7; heap.push(Fold { cost: s.at(pos[v as usize]).max(0.0) + tiny, u, v, su: stamp[u as usize], sv: stamp[v as usize] }) };
    for &(a, b) in edges.keys() { push(&mut heap, &q, &stamp, a, b); push(&mut heap, &q, &stamp, b, a) }
    let mut live = tris.len();
    while live > target {
        let Some(f) = heap.pop() else { break }; let (u, v) = (f.u as usize, f.v as usize); if stamp[u] != f.su || stamp[v] != f.sv { continue }
        let flips = of[u].iter().any(|&i| { let t = &tris[i as usize]; if !t.live || t.v.contains(&f.v) { return false } let a = normal(&pos, t.v); let b = normal(&pos, t.v.map(|x| if x == f.u { f.v } else { x })); dot(a, b) < 0.15 * len(a) * len(b) });
        if flips { continue }
        for i in std::mem::take(&mut of[u]) { let t = &mut tris[i as usize]; if !t.live { continue } if t.v.contains(&f.v) { t.live = false; live -= 1 } else { for x in &mut t.v { if *x == f.u { *x = f.v } } of[v].push(i) } }
        let s = q[u]; q[v].add(&s); stamp[u] += 1; stamp[v] += 1; of[v].retain(|&i| tris[i as usize].live);
        let mut near: Vec<u32> = of[v].iter().flat_map(|&i| tris[i as usize].v).filter(|&x| x != f.v).collect(); near.sort_unstable(); near.dedup();
        for x in near { push(&mut heap, &q, &stamp, f.v, x); push(&mut heap, &q, &stamp, x, f.v) }
    }
    if live > target + target / 4 { // pieces: the ones that show the least for what they cost go
        let mut up: Vec<u32> = (0..pos.len() as u32).collect(); fn root(up: &mut [u32], mut x: u32) -> u32 { while up[x as usize] != x { up[x as usize] = up[up[x as usize] as usize]; x = up[x as usize] } x }
        for t in tris.iter().filter(|t| t.live) { let a = root(&mut up, t.v[0]); for c in 1..3 { let b = root(&mut up, t.v[c]); up[b as usize] = a } }
        let mut size: HashMap<u32, (f32, usize)> = HashMap::new(); for t in tris.iter().filter(|t| t.live) { let e = size.entry(root(&mut up, t.v[0])).or_default(); e.0 += len(normal(&pos, t.v)); e.1 += 1 }
        let mut l: Vec<_> = size.into_iter().collect(); l.sort_by(|a, b| (a.1.0 / a.1.1 as f32).total_cmp(&(b.1.0 / b.1.1 as f32)).then(a.0.cmp(&b.0))); let mut gone = std::collections::HashSet::new();
        for (r, (_, n)) in l { if live <= target { break } gone.insert(r); live -= n }
        for i in 0..tris.len() { if tris[i].live && gone.contains(&root(&mut up, tris[i].v[0])) { tris[i].live = false } }
    }
    // corners again, with normals from the faces that are left
    let face: Vec<V> = tris.iter().map(|t| if t.live { normal(&pos, t.v) } else { [0.0; 3] }).collect();
    for l in &mut of { l.clear() } for (i, t) in tris.iter().enumerate() { if t.live { for c in t.v { of[c as usize].push(i as u32) } } }
    let mut out: Vec<Node> = nodes.iter().map(|n| Node { name: n.name.clone(), pos: vec![], nrm: vec![], idx: vec![], col: vec![], occ: vec![] }).collect(); let mut seen: HashMap<(u32, [i8; 3], [u8; 8], u8), u32> = HashMap::new();
    for (i, t) in tris.iter().enumerate() { if !t.live || len(face[i]) < 1e-12 { continue }
        let n = &nodes[t.node as usize]; let o = &mut out[t.node as usize]; let me = unit(face[i]);
        for c in 0..3 {
            let mut s = [0.0; 3]; for &j in &of[t.v[c] as usize] { if dot(unit(face[j as usize]), me) > 0.64 { s = add(s, face[j as usize]) } } let s = unit(s); let from = t.from[c] as usize; let occ = n.occ[from] / 6 * 6;
            let k = seen.entry((t.v[c], s.map(|x| (x * 24.0).round() as i8), n.col[from], occ)).or_insert_with(|| { o.pos.push(mul(pos[t.v[c] as usize], 1.0)); o.nrm.push(s); o.col.push(n.col[from]); o.occ.push(occ); o.pos.len() as u32 - 1 }); o.idx.push(*k);
        }
    }
    out.retain(|n| !n.idx.is_empty()); out
}
