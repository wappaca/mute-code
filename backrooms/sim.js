// テストプレイ：CPUだけで何千回も遊ばせて集計する
// node backrooms/sim.js [games]
const BR = require('./engine.js');
const GAMES = +process.argv[2] || 3000;

function run(players) {
  const res = { games: 0, rounds: [], turns: [], draws: 0, byMethod: {}, byRecipe: {}, dealt: {}, dealtMethod: {}, seatWins: [0, 0, 0, 0], stats: {}, blockedGames: 0, monstersStuck: 0, startEscape: 0 };
  for (let s = 1; s <= GAMES; s++) {
    const g = BR.simulate({ players, seed: s * 7919 + players });
    res.games++;
    for (const p of g.players) { res.dealt[p.recipe.id] = (res.dealt[p.recipe.id] || 0) + 1; res.dealtMethod[p.recipe.m] = (res.dealtMethod[p.recipe.m] || 0) + 1; }
    for (const k in g.stats) res.stats[k] = (res.stats[k] || 0) + g.stats[k];
    if (g.stats.blocks) res.blockedGames++;
    res.monstersStuck += g.tiles.filter(t => t.monster).length;
    if (g.winner < 0) { res.draws++; continue; }
    res.rounds.push(g.round); res.turns.push(g.turnsTaken + 1);
    const w = g.players[g.winner];
    res.byMethod[w.recipe.m] = (res.byMethod[w.recipe.m] || 0) + 1;
    res.byRecipe[w.recipe.id] = (res.byRecipe[w.recipe.id] || 0) + 1;
    const first = (g.winner - ((g.turnsTaken) - (g.round - 1) * players) + players * 9) % players;
    res.seatWins[(g.winner - first + players) % players]++;
  }
  return res;
}
const pct = (a, b) => (100 * a / b).toFixed(1) + '%';
const q = (arr, p) => { const s = arr.slice().sort((a, b) => a - b); return s[Math.floor(p * (s.length - 1))]; };
const avg = arr => (arr.reduce((a, b) => a + b, 0) / arr.length).toFixed(1);

for (const n of [3, 4]) {
  const r = run(n);
  console.log(`\n===== ${n}人 × ${r.games}ゲーム =====`);
  console.log(`決着まで: 平均 ${avg(r.rounds)} ラウンド（中央値 ${q(r.rounds, .5)}、早い1割 ${q(r.rounds, .1)}、遅い1割 ${q(r.rounds, .9)}）／合計 平均 ${avg(r.turns)} 手番`);
  console.log(`誰も出られない(${BR.MAX_ROUNDS}R超): ${pct(r.draws, r.games)}`);
  console.log('脱出方法ごとの勝率（その方法を配られた人が勝った割合）:');
  for (const m of ['item', 'kill', 'area']) console.log(`  ${BR.METHOD_JA[m]}: ${pct(r.byMethod[m] || 0, r.dealtMethod[m])}   （公平なら ${pct(1, n)}）`);
  console.log('手順ごとの勝率:');
  console.log('  ' + BR.RECIPES.map(x => `${x.id}:${pct(r.byRecipe[x.id] || 0, r.dealt[x.id] || 1)}`).join('  '));
  console.log('手番順の勝ち数:', r.seatWins.slice(0, n).join(' / '));
  const G = r.games;
  console.log(`1ゲームあたり: 交換の申し込み ${(r.stats.trades / G).toFixed(1)} 回（成立 ${(r.stats.tradesOk / G).toFixed(1)}）、嘘 ${(r.stats.lies / G).toFixed(1)}、封鎖 ${(r.stats.blocks / G).toFixed(1)}、封鎖で脱出を止めた ${(r.stats.blockedEscapes / G).toFixed(2)}、怪異で追い返し ${(r.stats.bounces / G).toFixed(1)}、怪異に捕まった ${((r.stats.caught||0) / G).toFixed(1)}、怪異討伐 ${(r.stats.kills / G).toFixed(1)}、捨て札 ${(r.stats.discards / G).toFixed(1)}`);
  console.log(`終了時に残っている怪異: 平均 ${(r.monstersStuck / G).toFixed(1)} 体`);
}
