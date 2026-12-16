// ノークリップ（バックルーム脱出ボードゲーム）ルールエンジン + CPU
// ブラウザ（window.BR）と Node（require）の両方で使う
(function (root) {
  'use strict';

  const N = 7, CENTER = 24, HAND_MAX = 4, MAX_ROUNDS = 80, ACTIONS = 2;

  const AREAS = [
    { id: 'yellow', ja: '黄色い部屋', en: 'YELLOW ROOMS', img: 'img/yellow.jpg' },
    { id: 'pool', ja: 'プール', en: 'POOLROOMS', img: 'img/pool.jpg' },
    { id: 'parking', ja: '駐車場', en: 'PARKING', img: 'img/parking.jpg' },
    { id: 'pipes', ja: '配管通路', en: 'PIPE TUNNELS', img: 'img/pipes.jpg' },
    { id: 'office', ja: '廃オフィス', en: 'OFFICE', img: 'img/office.jpg' }
  ];
  const AREA = Object.fromEntries(AREAS.map(a => [a.id, a]));
  const LETTERS = 'ABCDE';

  const ITEMS = {
    AW: { en: 'Almond Water', kana: 'アーモンド・ウォーター', n: 5 },
    VHS: { en: 'VHS Tape', kana: 'ブイエイチエス・テープ', n: 5 },
    EXS: { en: 'Exit Sign', kana: 'イグジット・サイン', n: 5 },
    LN: { en: 'Last Note', kana: 'ラスト・ノート', n: 5 },
    FB: { en: 'Flicker Bulb', kana: 'フリッカー・バルブ', n: 3, kills: 'PM' },
    SR: { en: 'Static Radio', kana: 'スタティック・レディオ', n: 2, kills: 'HW' }
  };
  const MONSTERS = {
    PM: { en: 'Pale Mouth', kana: 'ペイル・マウス', n: 3, weapon: 'FB' },
    HW: { en: 'Hollow Walker', kana: 'ホロウ・ウォーカー', n: 2, weapon: 'SR' }
  };
  const NOTHING_N = 20;

  // 15通りの脱出手順（ルールブックに全部公開）
  const RECIPES = [
    { id: 1, m: 'item', items: { AW: 1, VHS: 1, EXS: 1 }, exit: 'yellow-A' },
    { id: 2, m: 'item', items: { EXS: 1, LN: 1, AW: 1 }, exit: 'pool-C' },
    { id: 3, m: 'item', items: { VHS: 1, LN: 1, AW: 1 }, exit: 'pipes-E' },
    { id: 4, m: 'item', items: { EXS: 1, VHS: 1, LN: 1 }, exit: 'office-B' },
    { id: 5, m: 'item', items: { LN: 1, EXS: 1, VHS: 1 }, exit: 'parking-D' },
    { id: 6, m: 'kill', kills: { PM: 1 }, items: { AW: 1, VHS: 1 }, exit: 'pipes-A' },
    { id: 7, m: 'kill', kills: { HW: 1 }, items: { EXS: 1 }, exit: 'yellow-D' },
    { id: 8, m: 'kill', kills: { PM: 1 }, items: { LN: 1 }, exit: 'office-E' },
    { id: 9, m: 'kill', kills: { HW: 1 }, items: { LN: 1 }, exit: 'pool-B' },
    { id: 10, m: 'kill', kills: { PM: 1, HW: 1 }, items: {}, exit: 'parking-C' },
    { id: 11, m: 'area', area: { parking: 6 }, items: { AW: 1, EXS: 1 }, exit: 'office-A' },
    { id: 12, m: 'area', area: { pool: 6 }, items: { EXS: 1, LN: 1 }, exit: 'parking-B' },
    { id: 13, m: 'area', area: { pipes: 6 }, items: { LN: 1, AW: 1 }, exit: 'pool-E' },
    { id: 14, m: 'area', area: { office: 6 }, items: { VHS: 1, EXS: 1 }, exit: 'pipes-C' },
    { id: 15, m: 'area', area: { yellow: 6 }, items: { VHS: 1, LN: 1 }, exit: 'yellow-C' }
  ];
  RECIPES.forEach(r => { r.kills = r.kills || {}; r.area = r.area || {}; });
  const METHOD_JA = { item: 'アイテム集め', kill: '怪異を倒す', area: 'エリア開放' };

  // ---------- 乱数 ----------
  function rng(seed) {
    let a = (seed >>> 0) || 1;
    return function () {
      a |= 0; a = a + 0x6D2B79F5 | 0;
      let t = Math.imul(a ^ a >>> 15, 1 | a);
      t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t;
      return ((t ^ t >>> 14) >>> 0) / 4294967296;
    };
  }
  function shuffle(arr, R) {
    for (let i = arr.length - 1; i > 0; i--) { const j = Math.floor(R() * (i + 1)); [arr[i], arr[j]] = [arr[j], arr[i]]; }
    return arr;
  }
  const rc = i => [Math.floor(i / N), i % N];
  const idx = (r, c) => r * N + c;
  function neighbors(i) {
    const [r, c] = rc(i), out = [];
    if (r > 0) out.push(idx(r - 1, c)); if (r < N - 1) out.push(idx(r + 1, c));
    if (c > 0) out.push(idx(r, c - 1)); if (c < N - 1) out.push(idx(r, c + 1));
    return out;
  }
  const manhattan = (a, b) => { const [r1, c1] = rc(a), [r2, c2] = rc(b); return Math.abs(r1 - r2) + Math.abs(c1 - c2); };
  const count = (arr, x) => arr.reduce((n, y) => n + (y === x), 0);

  // ---------- ゲーム作成 ----------
  function newGame(opts) {
    const R = rng(opts.seed || (Date.now() & 0xffffffff));
    const nP = opts.players || 4;
    const locs = [];
    for (const a of AREAS) for (let k = 0; k < 2; k++) for (const L of LETTERS) locs.push({ area: a.id, letter: L, loc: a.id + '-' + L });
    shuffle(locs, R);
    const tiles = locs.slice(0, 49).map((t, i) => ({ i, ...t, content: null, revealed: false, monster: null }));
    const spareTile = locs[49];
    const deck = [];
    for (const k in ITEMS) for (let n = 0; n < ITEMS[k].n; n++) deck.push({ type: 'item', item: k });
    for (const k in MONSTERS) for (let n = 0; n < MONSTERS[k].n; n++) deck.push({ type: 'monster', m: k });
    for (let n = 0; n < NOTHING_N; n++) deck.push({ type: 'none' });
    shuffle(deck, R);
    for (const t of tiles) if (t.i !== CENTER) t.content = deck.pop();
    tiles[CENTER].revealed = true; tiles[CENTER].content = { type: 'none' };
    const unused = deck.slice();
    const recipeOrder = shuffle(RECIPES.slice(), R);
    const names = opts.names || ['あなた', 'CPU 1', 'CPU 2', 'CPU 3'];
    const players = [];
    for (let p = 0; p < nP; p++) {
      players.push({
        id: p, name: names[p] || ('CPU ' + p), human: !!(opts.human && opts.human.includes(p)),
        pos: CENTER, hand: [], recipe: recipeOrder[p], block: true, escaped: false,
        mem: { suspicion: {}, lastDist: {} }, known: {}
      });
    }
    const g = {
      R, tiles, spareTile, unused, players, turn: Math.floor(R() * nP), round: 1, turnsTaken: 0,
      killed: { PM: 0, HW: 0 }, blocks: {}, // loc -> tile index
      blockByPlayer: {}, log: [], winner: null, over: false,
      stats: { trades: 0, tradesOk: 0, lies: 0, blocks: 0, bounces: 0, kills: 0, blockedEscapes: 0, discards: 0 },
      publicHand: players.map(() => []), // 他人から見えている手札（めくって取ったもの）
      requests: players.map(() => []), // 交換で欲しがったアイテム（公開情報）
      discards: players.map(() => [])
    };
    return g;
  }

  function log(g, text, kind) { g.log.push({ round: g.round, text, kind: kind || '' }); }
  const cur = g => g.players[g.turn];

  // ---------- 判定 ----------
  function areaOpenCount(g, area) { return g.tiles.filter(t => t.area === area && t.revealed && t.i !== CENTER).length; }
  function missing(g, p, hand) {
    hand = hand || p.hand;
    const r = p.recipe, out = { items: {}, kills: {}, area: {}, total: 0 };
    for (const k in r.items) { const m = r.items[k] - count(hand, k); if (m > 0) { out.items[k] = m; out.total += m; } }
    for (const k in r.kills) { const m = r.kills[k] - g.killed[k]; if (m > 0) { out.kills[k] = m; out.total += m; } }
    for (const k in r.area) { const m = r.area[k] - areaOpenCount(g, k); if (m > 0) { out.area[k] = m; out.total += m; } }
    return out;
  }
  // 出口のマス。タイルは裏向きで始まるので、ふつうは表になったものだけ（all=true で全部）
  function exitTiles(g, loc, all) { return g.tiles.filter(t => t.loc === loc && (all || t.revealed)).map(t => t.i); }
  function isBlocked(g, i) { return g.blocks[g.tiles[i].loc] === i; }
  function canEscape(g, p) {
    if (p.escaped) return false;
    const t = g.tiles[p.pos];
    return t.loc === p.recipe.exit && !isBlocked(g, p.pos) && missing(g, p).total === 0;
  }
  function weaponFor(m) { return MONSTERS[m].weapon; }
  function canEnter(g, p, i) {
    const t = g.tiles[i];
    if (t.monster) return p.hand.includes(weaponFor(t.monster));
    return true;
  }
  function legalMoves(g, p) { return neighbors(p.pos).filter(i => canEnter(g, p, i)); }
  function canBlock(g, p, i) { return p.block && !g.over && g.tiles[i].revealed && g.blocks[g.tiles[i].loc] === undefined; }

  // ---------- 行動 ----------
  // 1マス進む。結果を返す（UIの演出用）
  // fight: 怪異をめくったとき武器があれば倒すか（既定: 倒す）
  function move(g, p, i, choices) {
    choices = choices || {};
    const t = g.tiles[i], from = p.pos, ev = { from, to: i, events: [] };
    if (t.monster) {
      const w = weaponFor(t.monster);
      if (!p.hand.includes(w)) throw new Error('weapon needed');
      kill(g, p, t, ev);
    }
    p.pos = i;
    if (!t.revealed) {
      t.revealed = true;
      const c = t.content;
      if (c.type === 'item') {
        p.hand.push(c.item); g.publicHand[p.id].push(c.item);
        ev.events.push({ type: 'item', item: c.item });
        log(g, `${p.name} は ${ITEMS[c.item].en}（${ITEMS[c.item].kana}）を見つけた`, 'item');
        if (p.hand.length > HAND_MAX) ev.needDiscard = true;
      } else if (c.type === 'monster') {
        t.monster = c.m;
        ev.events.push({ type: 'monster', m: c.m });
        log(g, `${p.name} の前に ${MONSTERS[c.m].en}（${MONSTERS[c.m].kana}）が現れた`, 'monster');
        const w = weaponFor(c.m);
        if (p.hand.includes(w) && choices.fight !== false) {
          kill(g, p, t, ev);
        } else {
          p.pos = from; g.stats.bounces++;
          ev.events.push({ type: 'bounce' });
          log(g, `${p.name} は逃げ戻った`, 'monster');
        }
      } else {
        ev.events.push({ type: 'none' });
        log(g, `${p.name}：何もない…`, 'none');
      }
    }
    return ev;
  }
  function kill(g, p, t, ev) {
    const m = t.monster, w = weaponFor(m);
    p.hand.splice(p.hand.indexOf(w), 1);
    removePublic(g, p.id, w);
    t.monster = null; g.killed[m]++; g.stats.kills++;
    ev.events.push({ type: 'kill', m });
    log(g, `${p.name} が ${ITEMS[w].en} で ${MONSTERS[m].en} を消した`, 'kill');
  }
  function removePublic(g, pid, item) { const a = g.publicHand[pid], k = a.indexOf(item); if (k >= 0) a.splice(k, 1); }
  function discard(g, p, handIdx) {
    const it = p.hand.splice(handIdx, 1)[0];
    removePublic(g, p.id, it); g.discards[p.id].push(it); g.stats.discards++;
    log(g, `${p.name} は ${ITEMS[it].en} を捨てた`, 'discard');
    return it;
  }
  function placeBlock(g, p, i) {
    if (!canBlock(g, p, i)) return false;
    const t = g.tiles[i];
    g.blocks[t.loc] = i; g.blockByPlayer[p.id] = i; p.block = false; g.stats.blocks++;
    log(g, `${p.name} が ${AREA[t.area].ja} ${t.letter} を封鎖した`, 'block');
    return true;
  }
  // 交換：offer = {idx, show, claim}, answer = {idx, show, claim}
  function doTrade(g, a, b, ai, bi) {
    const x = a.hand[ai], y = b.hand[bi];
    a.hand[ai] = y; b.hand[bi] = x;
    // 公開情報：伏せた交換は中身が見えないので、見えていた分だけ更新
    removePublic(g, a.id, x); removePublic(g, b.id, y);
    g.stats.tradesOk++;
  }
  function tryEscape(g, p) {
    if (!canEscape(g, p)) {
      const t = g.tiles[p.pos];
      if (t.loc === p.recipe.exit && isBlocked(g, p.pos) && missing(g, p).total === 0) g.stats.blockedEscapes++;
      return false;
    }
    for (const k in p.recipe.items) for (let n = 0; n < p.recipe.items[k]; n++) p.hand.splice(p.hand.indexOf(k), 1);
    p.escaped = true; g.winner = p.id; g.over = true;
    log(g, `${p.name} が脱出した！（手順${p.recipe.id}）`, 'win');
    return true;
  }
  // となりの裏向きのマスをこっそり見る（自分だけが中身を知る）
  function canPeek(g, p, i) { return !g.tiles[i].revealed && !p.known[i] && neighbors(p.pos).includes(i); }
  function peek(g, p, i) {
    if (!canPeek(g, p, i)) return null;
    p.known[i] = true;
    log(g, `${p.name} はとなりのマスをのぞき見した`, 'peek');
    return { tile: g.tiles[i], content: g.tiles[i].content };
  }
  // ラウンドの終わり：怪異が一番近い人へ1マス寄ってくる
  function monsterPhase(g) {
    const out = [];
    const mons = g.tiles.filter(t => t.monster).map(t => t.i);
    for (const from of mons) {
      const m = g.tiles[from].monster;
      if (!m) continue;
      const alive = g.players.filter(p => !p.escaped);
      if (!alive.length) break;
      let target = null, bd = Infinity;
      for (const p of alive) { const d = manhattan(from, p.pos); if (d < bd || (d === bd && g.R() < .5)) { bd = d; target = p; } }
      if (bd === 0) continue;
      const opts = neighbors(from).filter(i => !g.tiles[i].monster && manhattan(i, target.pos) < bd);
      if (!opts.length) continue;
      const to = opts[Math.floor(g.R() * opts.length)];
      g.tiles[from].monster = null; g.tiles[to].monster = m;
      const ev = { m, from, to, caught: [] };
      const here = g.players.filter(p => !p.escaped && p.pos === to);
      const hunter = here.find(p => p.hand.includes(weaponFor(m)));
      if (hunter) {
        const e2 = { events: [] }; kill(g, hunter, g.tiles[to], e2);
        ev.killedBy = hunter.id;
      } else if (here.length) {
        for (const p of here) {
          let dropped = null;
          p.pos = CENTER; g.stats.caught = (g.stats.caught || 0) + 1;
          ev.caught.push({ pid: p.id, dropped });
          log(g, `${MONSTERS[m].en} に捕まった ${p.name} はスタートへ飛ばされた${dropped ? `（${ITEMS[dropped].en} を落とした）` : ''}`, 'monster');
        }
      }
      out.push(ev);
    }
    return out;
  }
  function endTurn(g) {
    if (g.over) return;
    g.turnsTaken++;
    g.turn = (g.turn + 1) % g.players.length;
    g.monsterEvents = [];
    if (g.turnsTaken % g.players.length === 0) { g.round++; g.monsterEvents = monsterPhase(g); }
    if (g.round > MAX_ROUNDS) { g.over = true; g.winner = -1; log(g, '誰も出られなかった…', 'win'); }
  }

  // ---------- CPU ----------
  function bfs(g, p, from, opts) {
    opts = opts || {};
    const dist = new Array(49).fill(Infinity), prev = new Array(49).fill(-1);
    dist[from] = 0; const q = [from];
    while (q.length) {
      const u = q.shift();
      for (const v of neighbors(u)) {
        if (dist[v] !== Infinity) continue;
        const t = g.tiles[v];
        if (t.monster && !p.hand.includes(weaponFor(t.monster))) continue;
        if (!t.revealed && p.known[v] && t.content.type === 'monster' && !p.hand.includes(weaponFor(t.content.m))) continue;
        dist[v] = dist[u] + 1; prev[v] = u; q.push(v);
      }
    }
    return { dist, prev };
  }
  function stepToward(g, p, goals) {
    const { dist, prev } = bfs(g, p, p.pos);
    let best = -1, bd = Infinity;
    for (const gI of goals) if (dist[gI] < bd) { bd = dist[gI]; best = gI; }
    if (best < 0 || best === p.pos) return { step: null, dist: bd };
    let s = best; while (prev[s] !== p.pos) s = prev[s];
    return { step: s, dist: bd, goal: best };
  }
  // 手札1枚の価値（自分にとって）
  function cardValue(g, p, item, hand) {
    hand = hand || p.hand;
    const r = p.recipe, need = r.items[item] || 0, have = count(hand, item);
    if (need && have <= need) return 10;
    const mk = ITEMS[item].kills;
    if (mk) {
      const killNeed = (r.kills[mk] || 0) - g.killed[mk];
      if (killNeed > 0 && have <= killNeed) return 9;
      return 4; // 通り道を開けられる
    }
    return need ? 1 : 2;
  }
  function cpuDiscard(g, p) {
    while (p.hand.length > HAND_MAX) {
      let worst = 0, wv = Infinity;
      p.hand.forEach((it, k) => { const v = cardValue(g, p, it); if (v < wv) { wv = v; worst = k; } });
      discard(g, p, worst);
    }
  }
  // 相手の手順の推理（公開情報だけを使う）
  function suspicion(g, me, opp) {
    const sc = {};
    for (const r of RECIPES) {
      let s = 0;
      for (const it of g.requests[opp.id]) if (r.items[it]) s += 2;
      for (const it of g.publicHand[opp.id]) if (r.items[it]) s += 1;
      for (const it of g.discards[opp.id]) if (r.items[it]) s -= 2;
      for (const it of g.publicHand[opp.id]) { const k = ITEMS[it].kills; if (k && r.kills[k]) s += 1; }
      const ex = exitTiles(g, r.exit);
      if (ex.length) {
        const d = Math.min(...ex.map(e => manhattan(opp.pos, e)));
        const last = (me.mem.lastDist[opp.id] || {})[r.id];
        if (last !== undefined && last !== Infinity && d < last) s += 0.5;
      }
      sc[r.id] = s;
    }
    if (me.recipe) sc[me.recipe.id] -= 1; // 自分と同じ手順の可能性は低め（1枚しかない）
    return sc;
  }
  function rememberDist(g, me) {
    for (const o of g.players) {
      if (o.id === me.id) continue;
      const m = me.mem.lastDist[o.id] = me.mem.lastDist[o.id] || {};
      for (const r of RECIPES) m[r.id] = Math.min(...exitTiles(g, r.exit).map(e => manhattan(o.pos, e)));
    }
  }
  function cpuMaybeBlock(g, p) {
    if (!p.block) return false;
    let bestTile = -1, bestScore = 0;
    for (const o of g.players) {
      if (o.id === p.id || o.escaped) continue;
      const sc = suspicion(g, p, o);
      const ranked = RECIPES.slice().sort((a, b) => sc[b.id] - sc[a.id]);
      const top = ranked[0], conf = sc[top.id] - sc[ranked[1].id];
      if (sc[top.id] < 3 || top.exit === p.recipe.exit) continue;
      const ex = exitTiles(g, top.exit).filter(e => g.blocks[g.tiles[e].loc] === undefined);
      if (!ex.length) continue;
      ex.sort((a, b) => manhattan(o.pos, a) - manhattan(o.pos, b));
      const d = manhattan(o.pos, ex[0]);
      const score = sc[top.id] + conf * 2 - d;
      if (d <= 2 && score > bestScore) { bestScore = score; bestTile = ex[0]; }
    }
    if (bestTile >= 0) return placeBlock(g, p, bestTile);
    return false;
  }
  // CPUが交換を持ちかける。応答側がCPUなら cpuAnswer を使う。人間が相手なら呼び出し側がUIで処理
  function cpuTradeOffer(g, p) {
    const miss = missing(g, p);
    const wanted = Object.keys(miss.items);
    for (const k in miss.kills) if (!p.hand.includes(MONSTERS[k].weapon)) wanted.push(MONSTERS[k].weapon);
    if (!wanted.length || !p.hand.length) return null;
    // 手放してもいいカード
    let give = -1, gv = Infinity;
    p.hand.forEach((it, k) => { const v = cardValue(g, p, it); if (v < gv) { gv = v; give = k; } });
    if (gv >= 9) return null;
    for (const want of shuffle(wanted.slice(), g.R)) {
      const cands = g.players.filter(o => o.id !== p.id && !o.escaped && g.publicHand[o.id].includes(want));
      if (!cands.length) continue;
      const to = cands[Math.floor(g.R() * cands.length)];
      const lie = g.R() < 0.25;
      const offer = { idx: give, show: !lie, claim: lie ? want === 'AW' ? 'VHS' : 'AW' : p.hand[give] };
      return { to: to.id, want, offer };
    }
    return null;
  }
  // 交換を受けたCPUの返事：null（断る）か {idx, show, claim}
  function cpuAnswer(g, b, offer, want, fromId) {
    const k = b.hand.indexOf(want);
    if (k < 0) return null;
    const claimed = offer.claim;
    const trust = offer.show ? 1 : 0.6;
    const after = b.hand.slice(); after[k] = claimed;
    const gain = cardValue(g, b, claimed, after) - cardValue(g, b, want);
    if (gain <= 0) return null;
    if (g.R() > trust) return null;
    return { idx: k, show: true, claim: want };
  }
  function requestLog(g, p, want) { g.requests[p.id].push(want); }

  // CPUの1ターン（人間がからむ交換は onHumanTrade を呼ぶ。シミュレーションでは全員CPU）
  function cpuTurn(g, p, hooks) {
    hooks = hooks || {};
    const res = { moves: [], trade: null, block: false };
    // 1) 交換
    const off = cpuTradeOffer(g, p);
    if (off) {
      const b = g.players[off.to];
      requestLog(g, p, off.want); g.stats.trades++;
      if (!off.offer.show && off.offer.claim !== p.hand[off.offer.idx]) g.stats.lies++;
      let ans = null;
      if (b.human && hooks.askHuman) ans = hooks.askHuman(p, b, off);
      else if (!b.human) ans = cpuAnswer(g, b, off.offer, off.want, p.id);
      res.trade = { from: p.id, to: b.id, want: off.want, offer: off.offer, ok: !!ans, ans };
      if (ans && ans !== 'pending') {
        doTrade(g, p, b, off.offer.idx, ans.idx);
        log(g, `${p.name} と ${b.name} が交換した`, 'trade');
      } else if (ans !== 'pending') log(g, `${b.name} は ${p.name} の交換を断った`, 'trade');
      if (ans === 'pending') return res; // UIが続きを呼ぶ
    }
    return cpuTurnRest(g, p, res);
  }
  function cpuPlan(g, p) {
    const miss = missing(g, p);
    let goals = [];
    const exits = exitTiles(g, p.recipe.exit).filter(e => !isBlocked(g, e));
    const unrev = g.tiles.filter(t => !t.revealed && !(p.known[t.i] && t.content.type !== 'item')).map(t => t.i);
    if (miss.total === 0) goals = exits.length ? exits : unrev;
    else {
      for (const k in miss.kills) if (p.hand.includes(MONSTERS[k].weapon)) g.tiles.forEach(t => { if (t.monster === k) goals.push(t.i); });
      // のぞき見で欲しいアイテムがあるとわかっているマス
      g.tiles.forEach(t => { if (!t.revealed && p.known[t.i] && t.content.type === 'item' && (miss.items[t.content.item] || (ITEMS[t.content.item].kills && miss.kills[ITEMS[t.content.item].kills]))) goals.push(t.i); });
      if (!goals.length) {
        const areaNeed = Object.keys(miss.area);
        let pool = areaNeed.length ? unrev.filter(i => areaNeed.includes(g.tiles[i].area)) : [];
        if (!pool.length) pool = unrev;
        goals = pool;
        if (exits.length && goals.length > 1) {
          const { dist } = bfs(g, p, p.pos);
          const sc = i => dist[i] + 0.3 * Math.min(...exits.map(e => manhattan(i, e)));
          goals = [goals.reduce((a, b) => sc(a) <= sc(b) ? a : b)];
        }
      }
      if (!goals.length) goals = exits;
    }
    return stepToward(g, p, goals);
  }
  function cpuTurnRest(g, p, res) {
    res = res || { moves: [] };
    // 2) 封鎖
    res.block = cpuMaybeBlock(g, p);
    if (tryEscape(g, p)) { res.escaped = true; return res; }
    res.actions = [];
    for (let act = 0; act < ACTIONS && !g.over; act++) {
      const st = cpuPlan(g, p);
      if (st.step === null) break;
      // 何があるかわからないマスに、武器なしで踏み込む前にのぞく
      const t = g.tiles[st.step];
      const armed = p.hand.includes('FB') || p.hand.includes('SR');
      if (!t.revealed && !p.known[st.step] && !armed && act === 0 && g.R() < .7) {
        peek(g, p, st.step); res.actions.push({ type: 'peek', i: st.step }); continue;
      }
      const ev = move(g, p, st.step);
      res.moves.push(ev); res.actions.push({ type: 'move', ev });
      if (ev.needDiscard) cpuDiscard(g, p);
      if (tryEscape(g, p)) { res.escaped = true; break; }
    }
    rememberDist(g, p);
    return res;
  }

  // ---------- 全員CPUの1ゲーム（テストプレイ用） ----------
  function simulate(opts) {
    const g = newGame(opts);
    while (!g.over) { cpuTurn(g, cur(g)); endTurn(g); }
    return g;
  }

  const API = {
    N, CENTER, HAND_MAX, MAX_ROUNDS, AREAS, AREA, LETTERS, ITEMS, MONSTERS, RECIPES, METHOD_JA,
    newGame, cur, neighbors, ACTIONS, canPeek, peek, monsterPhase, rc, idx, manhattan, legalMoves, canEnter, canBlock, canEscape, missing, areaOpenCount,
    exitTiles, isBlocked, move, discard, placeBlock, doTrade, tryEscape, endTurn, log,
    cpuTurn, cpuTurnRest, cpuAnswer, cpuDiscard, cpuMaybeBlock, cardValue, requestLog, simulate, count
  };
  if (typeof module !== 'undefined' && module.exports) module.exports = API; else root.BR = API;
})(typeof window !== 'undefined' ? window : globalThis);
