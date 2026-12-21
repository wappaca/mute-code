/* ペンタジェム：ルール（画面なし。ブラウザとテストの両方で使う） */
(function (root) {
  const D = Math.PI / 180;
  const R = 1, A = R * Math.cos(36 * D);
  const u = a => [Math.cos(a * D), Math.sin(a * D)];

  function rng(a) { return () => { a |= 0; a = a + 0x6D2B79F5 | 0; let t = Math.imul(a ^ a >>> 15, 1 | a); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; }; }
  const shuf = (a, r = Math.random) => { for (let i = a.length - 1; i > 0; i--) { const j = Math.floor(r() * (i + 1)); [a[i], a[j]] = [a[j], a[i]]; } return a; };

  /* 宝石チップ：1色12枚（1×5・2×4・3×2・5×1）×5色 */
  const CHIPS = [];
  for (let c = 0; c < 5; c++) for (const [n, k] of [[1, 5], [2, 4], [3, 2], [5, 1]]) for (let i = 0; i < k; i++) CHIPS.push({ c, n });

  /* 通常タイル20枚：多い色＋少ない色。真ん中は1つしかない色の＋2 */
  const sr = rng(20261221);
  const TILES = [];
  for (let m = 0; m < 5; m++) {
    const others = [0, 1, 2, 3, 4].filter(x => x !== m);
    for (let v = 0; v < 4; v++) {
      const o = shuf(others.slice(), sr);
      const cs = v < 2 ? [m, m, m, o[0], o[1]] : [m, m, o[0], o[0], o[1]];
      const b = v < 2 ? o[v] : o[1];
      TILES.push({ c: shuf(cs, sr), b });
    }
  }
  /* 条件タイル9枚 */
  const CONDS = [];
  for (const [t, k] of [[10, 3], [14, 2], [18, 1]]) for (let i = 0; i < 3; i++) CONDS.push({ t, req: shuf([0, 1, 2, 3, 4], sr).slice(0, k).sort() });

  /* 盤の形：真ん中の条件タイルの5辺に通常タイル。隣どうしは真ん中の角（つなぎ目）で接する */
  const V = [...Array(5)].map((_, j) => u(90 + 72 * j).map(x => x * R));
  const PHI = [...Array(5)].map((_, i) => 90 + 72 * i + 36);
  const C = PHI.map(f => u(f).map(x => x * 2 * A));
  const posAng = (i, p) => PHI[i] + 216 + 72 * p;
  const posPt = (i, p, r = R) => { const v = u(posAng(i, p)); return [C[i][0] + v[0] * r, C[i][1] + v[1] * r]; };
  const JP = [...Array(5)].map(() => ({}));
  const JM = [...Array(5)].map(() => []);
  for (let i = 0; i < 5; i++) for (let p = 0; p < 5; p++) {
    const q = posPt(i, p);
    for (let j = 0; j < 5; j++) if (Math.hypot(q[0] - V[j][0], q[1] - V[j][1]) < 1e-6) { JP[i][p] = j; JM[j].push([i, p]); }
  }

  const kAt = (t, p) => (p - t.rot + 5) % 5;
  const gemAt = (pl, i, p) => { const t = pl.tiles[i]; return t.g[kAt(t, p)]; };
  const jFilled = (pl, j) => JM[j].some(([i, p]) => gemAt(pl, i, p) >= 0);
  const conn = pl => { let n = 0; for (let j = 0; j < 5; j++) if (jFilled(pl, j)) n++; return n; };

  function gems(pl) {
    const out = [];
    pl.tiles.forEach((t, i) => t.g.forEach((id, k) => {
      if (id < 0) return;
      const p = (k + t.rot) % 5, j = JP[i][p];
      out.push({ id, c: CHIPS[id].c, n: CHIPS[id].n, i, k, p, j: j === undefined ? -1 : j });
    }));
    return out;
  }
  function score(pl) {
    let s = 0;
    for (const g of gems(pl)) {
      s += g.n;
      let b = TILES[pl.tiles[g.i].d].b === g.c;
      if (!b && g.j >= 0) for (const [i2] of JM[g.j]) if (i2 !== g.i && TILES[pl.tiles[i2].d].b === g.c) b = true;
      if (b) s += 2;
    }
    return s;
  }
  const have = pl => new Set(gems(pl).map(g => g.c));
  const reqOK = pl => { const h = have(pl); return CONDS[pl.cond].req.every(c => h.has(c)); };
  const wins = pl => conn(pl) === 5 && reqOK(pl) && score(pl) >= CONDS[pl.cond].t;

  /* 色cのチップを置ける場所 */
  function spots(pl, c) {
    const out = [];
    pl.tiles.forEach((t, i) => {
      for (let k = 0; k < 5; k++) {
        if (TILES[t.d].c[k] !== c || t.g[k] >= 0) continue;
        const p = (k + t.rot) % 5, j = JP[i][p];
        if (j !== undefined && jFilled(pl, j)) continue;
        out.push({ i, k, j: j === undefined ? -1 : j });
      }
    });
    return out;
  }
  function canRot(pl, i, r) {
    const t = pl.tiles[i], old = t.rot; t.rot = r;
    let ok = true;
    for (let j = 0; j < 5 && ok; j++) { let n = 0; for (const [ii, p] of JM[j]) if (gemAt(pl, ii, p) >= 0) n++; if (n > 1) ok = false; }
    t.rot = old; return ok;
  }
  function nextRot(pl, i) { for (let s = 1; s < 5; s++) { const r = (pl.tiles[i].rot + s) % 5; if (canRot(pl, i, r)) return r; } return -1; }

  /* ---- ゲームの進行（ホストだけが動かす） ---- */
  function deal(n, rand = Math.random) {
    const td = shuf([...Array(20).keys()], rand);
    const pl = [];
    for (let s = 0; s < n; s++) {
      const ds = td.splice(0, 5);
      const cols = new Set(ds.flatMap(d => TILES[d].c));
      pl.push({ tiles: ds.map(d => ({ d, rot: Math.floor(rand() * 5), g: [-1, -1, -1, -1, -1] })), cond: -1 });
      pl[s]._cols = cols;
    }
    const cd = shuf([...Array(9).keys()], rand);
    for (const p of pl) {
      let ix = cd.findIndex(c => CONDS[c].req.every(x => p._cols.has(x)));
      if (ix < 0) ix = 0;
      p.cond = cd.splice(ix, 1)[0];
      delete p._cols;
    }
    return pl;
  }
  function newGame(n, rand = Math.random) {
    const S = { pl: deal(n, rand), bag: shuf([...CHIPS.keys()], rand), disc: [], market: [-1, -1, -1, -1, -1], order: [], oi: 0, rnd: 0, win: -1, last: null };
    newRound(S, rand);
    return S;
  }
  const canAct = (S, s) => S.market.some(id => id >= 0 && spots(S.pl[s], CHIPS[id].c).length > 0);
  function newRound(S, rand = Math.random, depth = 0) {
    S.market.forEach(id => { if (id >= 0) S.disc.push(id); });
    S.market = [];
    for (let m = 0; m < 5; m++) {
      if (!S.bag.length) { S.bag = shuf(S.disc, rand); S.disc = []; }
      S.market.push(S.bag.length ? S.bag.pop() : -1);
    }
    S.order = S.pl.map((p, s) => ({ s, c: conn(p), r: rand() })).sort((a, b) => a.c - b.c || a.r - b.r).map(x => x.s);
    S.oi = 0; S.rnd++;
    advance(S, rand, depth);
  }
  function advance(S, rand = Math.random, depth = 0) {
    while (S.oi < S.order.length && !canAct(S, S.order[S.oi])) S.oi++;
    if (S.oi >= S.order.length || S.market.every(x => x < 0)) { if (depth < 30) newRound(S, rand, depth + 1); }
  }
  const cur = S => S.order[S.oi];
  function take(S, s, m, i, k, rand = Math.random) {
    if (S.win >= 0 || cur(S) !== s) return false;
    const id = S.market[m]; if (!(id >= 0)) return false;
    const pl = S.pl[s];
    if (!spots(pl, CHIPS[id].c).some(x => x.i === i && x.k === k)) return false;
    pl.tiles[i].g[k] = id; S.market[m] = -1;
    S.last = { id, s };
    if (wins(pl)) { S.win = s; return true; }
    S.oi++; advance(S, rand);
    return true;
  }
  function rotate(S, s, i) {
    if (S.win >= 0) return false;
    const pl = S.pl[s], r = nextRot(pl, i);
    if (r < 0) return false;
    pl.tiles[i].rot = r;
    if (wins(pl)) S.win = s;
    return true;
  }

  /* CPU：つなぎ目を埋める→条件の色→点数、の順に欲しがる */
  function cpuMove(S, s) {
    const pl = S.pl[s];
    let best = null;
    const before = { c: conn(pl), q: reqOK(pl), sc: score(pl) };
    S.market.forEach((id, m) => {
      if (id < 0) return;
      const ch = CHIPS[id];
      pl.tiles.forEach((t, i) => {
        const orig = t.rot;
        for (let d = 0; d < 5; d++) {
          const r = (orig + d) % 5;
          if (d && !canRot(pl, i, r)) continue;
          t.rot = r;
          for (const sp of spots(pl, ch.c)) {
            if (sp.i !== i && d) continue;
            pl.tiles[sp.i].g[sp.k] = id;
            const v = (wins(pl) ? 1000 : 0) + (conn(pl) - before.c) * 10 + (!before.q && reqOK(pl) ? 6 : 0) + (score(pl) - before.sc) - d * 0.3 + Math.random() * 0.5;
            pl.tiles[sp.i].g[sp.k] = -1;
            if (!best || v > best.v) best = { v, m, i: sp.i, k: sp.k, rotTile: d ? i : -1, rot: r };
          }
          t.rot = orig;
        }
      });
    });
    return best;
  }
  function cpuPlay(S, s, rand = Math.random) {
    const mv = cpuMove(S, s);
    if (!mv) { S.oi++; advance(S, rand); return; }
    if (mv.rotTile >= 0) S.pl[s].tiles[mv.rotTile].rot = mv.rot;
    take(S, s, mv.m, mv.i, mv.k, rand);
  }

  const api = { R, A, V, PHI, C, posAng, posPt, JP, JM, CHIPS, TILES, CONDS, rng, shuf, conn, gems, score, reqOK, wins, spots, canRot, nextRot, newGame, newRound, take, rotate, cur, cpuMove, cpuPlay, kAt };
  if (typeof module !== 'undefined') module.exports = api; else root.GEM = api;
})(this);
