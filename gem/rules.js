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
  for (const [t, k] of [[21, 3], [22, 2], [23, 1]]) for (let i = 0; i < 3; i++) CONDS.push({ t, req: shuf([0, 1, 2, 3, 4], sr).slice(0, k).sort() });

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
  /* 点数はつなぎ目の宝石だけ。外側の角は回してつなぎ目に持ってくるための控え */
  function score(pl) {
    let s = 0;
    for (const g of gems(pl)) {
      if (g.j < 0) continue;
      s += g.n;
      let b = TILES[pl.tiles[g.i].d].b === g.c;
      if (!b && g.j >= 0) for (const [i2] of JM[g.j]) if (i2 !== g.i && TILES[pl.tiles[i2].d].b === g.c) b = true;
      if (b) s += 2;
    }
    return s;
  }
  const have = pl => new Set(gems(pl).filter(g => g.j >= 0).map(g => g.c));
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

  /* ---- ゲームの進行（ホストだけが動かす） ----
     1. 場に5枚並べる
     2. 全員いっせいに1枚選ぶ（選んだものはオープンまで秘密）
     3. かぶったら、つながりが少ない人が取る。同じ数ならじゃんけん
     4. 負けた人は残りからもう一度いっせいに選ぶ
     5. 取ったチップを全員が自分のタイルに置く → 残りは捨てて1へ */
  function deal(n, rand = Math.random) {
    const td = shuf([...Array(20).keys()], rand);
    const pl = [];
    for (let s = 0; s < n; s++) {
      const ds = td.splice(0, 5);
      pl.push({ tiles: ds.map(d => ({ d, rot: Math.floor(rand() * 5), g: [-1, -1, -1, -1, -1] })), cond: -1, _cols: new Set(ds.flatMap(d => TILES[d].c)) });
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
    const S = { n, pl: deal(n, rand), bag: shuf([...CHIPS.keys()], rand), disc: [], market: [-1, -1, -1, -1, -1],
      phase: 'choose', need: Array(n).fill(false), pick: Array(n).fill(-1), hold: Array(n).fill(-1), lose: Array(n).fill(false),
      rev: null, rl: null, wins: [], rnd: 0, put: 0, idle: 0 };
    newRound(S, rand);
    return S;
  }
  const canChoose = (S, s) => S.market.some(id => id >= 0 && spots(S.pl[s], CHIPS[id].c).length > 0);
  function newRound(S, rand = Math.random, depth = 0) {
    S.market.forEach(id => { if (id >= 0) S.disc.push(id); });
    S.market = [];
    for (let m = 0; m < 5; m++) {
      if (!S.bag.length) { S.bag = shuf(S.disc, rand); S.disc = []; }
      S.market.push(S.bag.length ? S.bag.pop() : -1);
    }
    S.rnd++; S.hold.fill(-1); S.lose.fill(false); S.rl = null; S.rev = null;
    for (let s = 0; s < S.n; s++) S.need[s] = canChoose(S, s);
    S.pick.fill(-1);
    if (!S.need.some(x => x)) { if (depth < 8) newRound(S, rand, depth + 1); else stall(S, rand); return; }
    S.phase = 'choose';
  }
  /* 誰もチップを置けなくなったら、その時点の点数が一番高い人の勝ち（同点はルーレット） */
  function stall(S, rand = Math.random) {
    S.stalled = true;
    const best = Math.max(...S.pl.map(score)), top = S.pl.map((p, s) => s).filter(s => score(S.pl[s]) === best);
    if (top.length === 1) { S.wins = top; S.phase = 'over'; return; }
    S.rl = [{ m: -1, who: top, win: top[Math.floor(rand() * top.length)] }]; S.phase = 'roulette';
  }
  function choose(S, s, m) {
    if (S.phase !== 'choose' || !S.need[s]) return false;
    const id = S.market[m];
    if (!(id >= 0) || !spots(S.pl[s], CHIPS[id].c).length) return false;
    S.pick[s] = m;
    tidy(S);
    return true;
  }
  function award(S, m, s) { S.hold[s] = S.market[m]; S.market[m] = -1; }
  /* オープン後の処理（ホストが少し見せてから呼ぶ）。かぶったらルーレット */
  function resolve(S, rand = Math.random) {
    if (S.phase !== 'reveal') return false;
    const by = {};
    S.pick.forEach((m, s) => { if (m >= 0) (by[m] = by[m] || []).push(s); });
    S.pick.fill(-1); S.need.fill(false); S.lose.fill(false); S.rev = null;
    const rl = [];
    for (const m in by) {
      const who = by[m];
      if (who.length === 1) { award(S, +m, who[0]); continue; }
      const win = who[Math.floor(rand() * who.length)];
      who.forEach(s => { if (s !== win) S.lose[s] = true; });
      rl.push({ m: +m, who, win });
    }
    if (rl.length) { S.rl = rl; S.phase = 'roulette'; return true; }
    return next(S);
  }
  /* ルーレットを見せ終わったら呼ぶ */
  function rlDone(S) {
    if (S.phase !== 'roulette') return false;
    const rl = S.rl; S.rl = null;
    if (rl[0].m < 0) { S.wins = [rl[0].win]; S.phase = 'over'; return true; }
    rl.forEach(r => award(S, r.m, r.win));
    return next(S);
  }
  function next(S) {
    let any = false;
    for (let s = 0; s < S.n; s++) { S.need[s] = S.lose[s] && S.hold[s] < 0 && canChoose(S, s); if (S.need[s]) any = true; }
    S.lose.fill(false);
    if (any) { S.phase = 'choose'; return true; }
    S.phase = 'place';
    tidy(S);
    return true;
  }
  function place(S, s, i, k) {
    if (S.phase !== 'place') return false;
    const id = S.hold[s]; if (!(id >= 0)) return false;
    const pl = S.pl[s];
    if (!spots(pl, CHIPS[id].c).some(x => x.i === i && x.k === k)) return false;
    pl.tiles[i].g[k] = id; S.hold[s] = -1; S.put++;
    if (S.hold.every(x => x < 0)) endPlace(S);
    return true;
  }
  function endPlace(S, rand = Math.random) {
    S.idle = S.put ? 0 : S.idle + 1; S.put = 0;
    const ws = S.pl.map((p, s) => s).filter(s => wins(S.pl[s]));
    if (ws.length) {
      const best = Math.max(...ws.map(s => score(S.pl[s]))), top = ws.filter(s => score(S.pl[s]) === best);
      if (top.length === 1) { S.wins = top; S.phase = 'over'; return; }
      /* 同じ点数で同時に達成したら、ルーレットで決める */
      S.rl = [{ m: -1, who: top, win: top[Math.floor(rand() * top.length)] }]; S.phase = 'roulette'; return;
    }
    if (S.idle >= 5) { stall(S, rand); return; }
    newRound(S, rand);
  }
  function rotate(S, s, i) {
    if (S.phase === 'over' || (S.rl && S.rl[0].m < 0)) return false;
    const pl = S.pl[s], r = nextRot(pl, i);
    if (r < 0) return false;
    pl.tiles[i].rot = r;
    if (wins(pl)) { S.wins = [s]; S.phase = 'over'; return true; }
    tidy(S);
    return true;
  }

  /* 回転などで選べなくなった人を待たないようにする */
  function tidy(S) {
    if (S.phase === 'choose') {
      for (let s = 0; s < S.n; s++) {
        if (!S.need[s]) continue;
        const m = S.pick[s];
        if (m >= 0 && !(S.market[m] >= 0 && spots(S.pl[s], CHIPS[S.market[m]].c).length)) S.pick[s] = -1;
        if (S.pick[s] < 0 && !canChoose(S, s)) S.need[s] = false;
      }
      if (S.need.every((x, i) => !x || S.pick[i] >= 0)) {
        if (S.pick.some(m => m >= 0)) { S.phase = 'reveal'; S.rev = S.pick.slice(); }
        else { S.phase = 'place'; }
      }
    }
    if (S.phase === 'place') {
      for (let s = 0; s < S.n; s++) if (S.hold[s] >= 0 && !spots(S.pl[s], CHIPS[S.hold[s]].c).length) { S.disc.push(S.hold[s]); S.hold[s] = -1; }
      if (S.hold.every(x => x < 0)) endPlace(S);
    }
  }

  /* CPU：つなぎ目を埋める→条件の色→点数、の順に欲しがる */
  function cpuEval(S, s, cands) {
    const pl = S.pl[s];
    let best = null;
    const before = { c: conn(pl), q: reqOK(pl), sc: score(pl) };
    for (const { m, id } of cands) {
      const ch = CHIPS[id];
      pl.tiles.forEach((t, i) => {
        const orig = t.rot;
        for (let d = 0; d < 5; d++) {
          const r = (orig + d) % 5;
          if (d && !canRot(pl, i, r)) continue;
          t.rot = r;
          for (const sp of spots(pl, ch.c)) {
            if (d && sp.i !== i) continue;
            pl.tiles[sp.i].g[sp.k] = id;
            const v = (wins(pl) ? 1000 : 0) + (conn(pl) - before.c) * 10 + (!before.q && reqOK(pl) ? 6 : 0) + (score(pl) - before.sc) - d * 0.3 + Math.random() * 0.5;
            pl.tiles[sp.i].g[sp.k] = -1;
            if (!best || v > best.v) best = { v, m, i: sp.i, k: sp.k, rotTile: d ? i : -1, rot: r };
          }
          t.rot = orig;
        }
      });
    }
    return best;
  }
  function cpuChoose(S, s) {
    const c = []; S.market.forEach((id, m) => { if (id >= 0) c.push({ m, id }); });
    const b = cpuEval(S, s, c); if (!b) return false;
    const t = b.rotTile >= 0 ? S.pl[s].tiles[b.rotTile] : null, o = t ? t.rot : 0;
    if (t) t.rot = b.rot;
    if (choose(S, s, b.m)) return true;
    if (t) t.rot = o;
    const m = S.market.findIndex(id => id >= 0 && spots(S.pl[s], CHIPS[id].c).length);
    return m >= 0 ? choose(S, s, m) : false;
  }
  function cpuPlace(S, s) {
    const id = S.hold[s]; if (!(id >= 0)) return false;
    const b = cpuEval(S, s, [{ m: -1, id }]); if (!b) return false;
    const t = b.rotTile >= 0 ? S.pl[s].tiles[b.rotTile] : null, o = t ? t.rot : 0;
    if (t) t.rot = b.rot;
    if (place(S, s, b.i, b.k)) return true;
    if (t) t.rot = o;
    const sp = spots(S.pl[s], CHIPS[id].c)[0];
    return sp ? place(S, s, sp.i, sp.k) : false;
  }
  /* 今このプレイヤーがやること（CPUと画面の両方で使う） */
  function todo(S, s) {
    if (S.phase === 'choose' && S.need[s] && S.pick[s] === -1) return 'choose';
    if (S.phase === 'place' && S.hold[s] >= 0) return 'place';
    return '';
  }
  /* CPU：今より良くなる回し方があれば回す */
  function cpuTune(S, s) {
    if (S.phase === 'over' || (S.rl && S.rl[0].m < 0)) return;
    const pl = S.pl[s], val = () => (wins(pl) ? 1000 : 0) + score(pl) + conn(pl) * 3 + (reqOK(pl) ? 5 : 0);
    let base = val(), best = null;
    pl.tiles.forEach((t, i) => { const o = t.rot; for (let d = 1; d < 5; d++) { const r = (o + d) % 5; if (!canRot(pl, i, r)) continue; t.rot = r; const v = val(); if (v > base + .5 && (!best || v > best.v)) best = { v, i, r }; t.rot = o; } });
    if (best) { pl.tiles[best.i].rot = best.r; if (wins(pl)) { S.wins = [s]; S.phase = 'over'; } else tidy(S); }
  }
  function cpuStep(S, s) {
    cpuTune(S, s);
    const t = todo(S, s);
    if (t === 'choose') return cpuChoose(S, s);
    if (t === 'place') return cpuPlace(S, s);
    return false;
  }
  /* 相手に送る前に、まだ秘密のもの（選んだチップ・出した手）を隠す */
  function view(S, s) {
    const v = JSON.parse(JSON.stringify(S));
    v.bag = v.bag.map(() => 0);
    if (v.phase === 'choose') v.pick = v.pick.map((m, i) => i === s ? m : m >= 0 ? -2 : -1);
    return v;
  }

  const api = { R, A, V, PHI, C, posAng, posPt, JP, JM, CHIPS, TILES, CONDS, rng, shuf, conn, jFilled, gems, score, reqOK, wins, spots, canRot, nextRot, newGame, newRound, choose, resolve, rlDone, place, rotate, todo, cpuStep, cpuTune, cpuEval, view, kAt };
  if (typeof module !== 'undefined') module.exports = api; else root.GEM = api;
})(this);
