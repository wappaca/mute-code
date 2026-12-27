// なあ、これ✊やろうぜ：カードの写真。えらぶ・位置を合わせる画面と、この端末の中だけの保存（IndexedDB）。写真はどこにも送らない
mergeInto(LibraryManager.library, {
 $NKP: {
  W: 363, H: 521, S: 2048, db: null, over: null, mem: {},
  open: function (cb) {
   if (NKP.db) return cb(NKP.db);
   try {
    var r = indexedDB.open("naakore-photo", 1);
    r.onupgradeneeded = function () { r.result.createObjectStore("p"); };
    r.onsuccess = function () { NKP.db = r.result; cb(r.result); };
    r.onerror = function () { cb(null); };
   } catch (e) { cb(null); }
  },
  put: function (id, v, done) {
   NKP.open(function (db) {
    if (!db) return done(false);
    try { var t = db.transaction("p", "readwrite"), s = t.objectStore("p"); if (v) s.put(v, id); else s.delete(id); t.oncomplete = function () { done(true); }; t.onerror = t.onabort = function () { done(false); }; } catch (e) { done(false); }
   });
  },
  load: function (go) {
   NKP.open(function (db) {
    var end = function () { SendMessage(go, "OnPhoto", "done||"); }; if (!db) return end();
    try {
     var c = db.transaction("p").objectStore("p").openCursor();
     c.onsuccess = function () { var k = c.result; if (!k) return end(); SendMessage(go, "OnPhoto", "load|" + k.key + "|" + k.value); k.continue(); }; c.onerror = end;
    } catch (e) { end(); }
   });
  },
  el: function (tag, css, parent, text) { var e = document.createElement(tag); e.style.cssText = css; if (text) e.textContent = text; if (parent) parent.appendChild(e); return e; },
  edit: function (go, id, cell, name, has) {
   if (document.getElementById("nk-photo")) return;
   var W = NKP.W, H = NKP.H, el = NKP.el, img = null, x = 0, y = 0, z = 1, rot = 0, busy = false;
   var FN = "font-family:'M PLUS Rounded 1c','Hiragino Maru Gothic ProN','Yu Gothic UI',system-ui,sans-serif;font-weight:800;";
   var bg = el("div", "position:fixed;inset:0;z-index:50;display:flex;flex-direction:column;align-items:center;justify-content:center;gap:12px;box-sizing:border-box;padding:max(12px,env(safe-area-inset-top)) 12px max(12px,env(safe-area-inset-bottom));background:rgba(8,13,36,.94);color:#fff;touch-action:none;overflow:hidden;" + FN, document.fullscreenElement || document.body); bg.id = "nk-photo";
   ["pointerdown", "pointerup", "pointermove", "mousedown", "mouseup", "mousemove", "touchstart", "touchend", "touchmove", "wheel", "keydown", "keyup"].forEach(function (n) { bg.addEventListener(n, function (e) { e.stopPropagation(); }, { passive: true }); });
   var wide = innerWidth > innerHeight, row = el("div", "display:flex;align-items:center;justify-content:center;gap:" + (wide ? "34px" : "12px") + ";flex-direction:" + (wide ? "row" : "column") + ";", bg);
   var h = Math.min(wide ? innerHeight - 40 : innerHeight - 405, 521, (Math.min(innerWidth, 420) - 60) * H / W), w = h * W / H, dpr = Math.min(window.devicePixelRatio || 1, 2);
   var left = el("div", "display:flex;flex-direction:column;align-items:center;gap:8px;", row); if (!wide) el("div", "font-size:22px;color:#FFD24A;", left, "「" + name + "」の写真");
   var cv = el("canvas", "width:" + w + "px;height:" + h + "px;border-radius:" + 26 * w / W + "px;background:#22376B;touch-action:none;cursor:grab;box-shadow:0 0 0 5px #f5f3ea,0 12px 34px rgba(0,0,0,.5);", left); cv.width = Math.round(w * dpr); cv.height = Math.round(h * dpr);
   var side = el("div", "display:flex;flex-direction:column;align-items:center;gap:8px;width:min(330px,88vw);", row); if (wide) el("div", "font-size:26px;color:#FFD24A;", side, "「" + name + "」の写真");
   var msg = el("div", "font-size:14px;line-height:1.5;text-align:center;color:#C8D4F0;min-height:21px;", side, "写真をえらんでね");
   var zr = el("div", "display:none;align-items:center;gap:10px;width:100%;", side), rg = el("input", "flex:1;height:34px;accent-color:#FFC83D;touch-action:none;", zr); rg.type = "range"; rg.min = 0; rg.max = 100; rg.value = 0; rg.setAttribute("aria-label", "大きさ");
   var B = "display:flex;align-items:center;justify-content:center;box-sizing:border-box;min-height:50px;border:0;border-radius:16px;font-size:19px;cursor:pointer;touch-action:manipulation;" + FN;
   var rb = el("button", B + "width:88px;min-height:40px;font-size:15px;background:#22376B;color:#fff;", zr, "まわす");
   var pick = el("label", B + "position:relative;overflow:hidden;width:100%;background:#4DA8FF;color:#fff;", side, "写真をえらぶ"), inp = el("input", "position:absolute;inset:0;opacity:0;font-size:80px;cursor:pointer;", pick); inp.type = "file"; inp.accept = "image/*"; inp.id = "nk-photo-file";
   var ok = el("button", B + "display:none;width:100%;background:#FFC83D;color:#22305f;", side, "これにする");
   var two = el("div", "display:flex;gap:10px;width:100%;", side), rm = has ? el("button", B + "flex:1;min-height:42px;font-size:15px;background:#22376B;color:#ffb8b8;", two, "もとの絵にもどす") : null;
   var no = el("button", B + "flex:1;min-height:42px;font-size:15px;background:rgba(255,255,255,.08);color:#C8D4F0;", two, "やめる");
   el("div", "font-size:12px;line-height:1.5;text-align:center;color:#8FA0CC;", side, "写真は この端末の中だけに保存。どこにも送りません");
   var iw = function () { return rot % 2 ? img.height : img.width; }, ih = function () { return rot % 2 ? img.width : img.height; }, base = function () { return Math.max(W / iw(), H / ih()); };
   var fix = function () { var s = base() * z, a = Math.max(0, (iw() * s - W) / 2), b = Math.max(0, (ih() * s - H) / 2); x = Math.max(-a, Math.min(a, x)); y = Math.max(-b, Math.min(b, y)); };
   var paint = function (c, k, ov) {
    c.setTransform(k, 0, 0, k, 0, 0); c.imageSmoothingQuality = "high"; c.fillStyle = "#22376B"; c.fillRect(0, 0, W, H);
    if (img) { var s = base() * z; c.save(); c.translate(W / 2 + x, H / 2 + y); c.rotate(rot * Math.PI / 2); c.drawImage(img, -img.width * s / 2, -img.height * s / 2, img.width * s, img.height * s); c.restore(); }
    if (ov && NKP.over) c.drawImage(NKP.over, (cell % 5 + .5) * NKP.S / 5 - W / 2, (Math.floor(cell / 5) + .5) * NKP.S / 3 - H / 2, W, H, 0, 0, W, H);
   };
   var draw = function () { paint(cv.getContext("2d"), cv.width / W, true); };
   var zoom = function (n, px, py) { n = Math.max(1, Math.min(5, n)); var r = n / z; x = px - (px - x) * r; y = py - (py - y) * r; z = n; rg.value = Math.log(z) / Math.log(5) * 100; fix(); draw(); };
   var set = function (i) { img = i; x = y = 0; z = 1; rot = 0; rg.value = 0; zr.style.display = "flex"; ok.style.display = "flex"; pick.firstChild.nodeValue = "ほかの写真にする"; pick.style.background = "#22376B"; msg.textContent = "指でうごかす・2本指で大きさを変える"; if (matchMedia("(pointer:fine)").matches) msg.textContent = "ドラッグでうごかす・ホイールで大きさを変える"; busy = false; fix(); draw(); };
   var bad = function () { busy = false; msg.textContent = "この写真は読めませんでした。JPEG か PNG の写真でためしてね"; };
   inp.onchange = function () {
    var f = inp.files && inp.files[0]; inp.value = ""; if (!f || busy) return; busy = true; msg.textContent = "読みこみ中…"; var u = URL.createObjectURL(f), i = new Image();
    i.onload = function () { try { var m = 1600 / Math.max(i.naturalWidth, i.naturalHeight); if (!i.naturalWidth) return bad(); m = Math.min(1, m); var c = document.createElement("canvas"); c.width = Math.max(1, Math.round(i.naturalWidth * m)); c.height = Math.max(1, Math.round(i.naturalHeight * m)); c.getContext("2d").drawImage(i, 0, 0, c.width, c.height); set(c); } catch (e) { bad(); } URL.revokeObjectURL(u); };
    i.onerror = function () { URL.revokeObjectURL(u); bad(); }; i.src = u;
   };
   var pt = {}, pos = function (e) { var r = cv.getBoundingClientRect(); return [(e.clientX - r.left) * W / r.width - W / 2, (e.clientY - r.top) * H / r.height - H / 2]; };
   cv.addEventListener("pointerdown", function (e) { if (!img) return; e.preventDefault(); try { cv.setPointerCapture(e.pointerId); } catch (_) { } pt[e.pointerId] = pos(e); });
   cv.addEventListener("pointermove", function (e) {
    if (!pt[e.pointerId]) return; var q = pos(e), o = pt[e.pointerId], ks = Object.keys(pt);
    if (ks.length >= 2) { var ot = pt[ks[0] == e.pointerId ? ks[1] : ks[0]], d0 = Math.hypot(o[0] - ot[0], o[1] - ot[1]), d1 = Math.hypot(q[0] - ot[0], q[1] - ot[1]); x += (q[0] - o[0]) / 2; y += (q[1] - o[1]) / 2; if (d0 > 4) zoom(z * d1 / d0, (q[0] + ot[0]) / 2, (q[1] + ot[1]) / 2); }
    else { x += q[0] - o[0]; y += q[1] - o[1]; fix(); draw(); } pt[e.pointerId] = q;
   });
   ["pointerup", "pointercancel", "lostpointercapture"].forEach(function (n) { cv.addEventListener(n, function (e) { delete pt[e.pointerId]; }); });
   cv.addEventListener("wheel", function (e) { if (!img) return; e.preventDefault(); var q = pos(e); zoom(z * Math.exp(-e.deltaY * .0015), q[0], q[1]); }, { passive: false });
   rg.oninput = function () { zoom(Math.pow(5, rg.value / 100), 0, 0); }; rb.onclick = function () { rot = (rot + 1) % 4; x = y = 0; fix(); draw(); };
   var shut = function () { window.removeEventListener("resize", shut0); bg.remove(); }, shut0 = function () { if (!img) shut(); }; window.addEventListener("resize", shut0);
   no.onclick = shut;
   ok.onclick = function () { if (!img) return; var c = document.createElement("canvas"); c.width = W; c.height = H; paint(c.getContext("2d"), 1, false); var v = c.toDataURL("image/jpeg", .9).split(",")[1]; shut(); SendMessage(go, "OnPhoto", "set|" + id + "|" + v); NKP.put(id, v, function (k) { if (!k) SendMessage(go, "OnPhoto", "nosave||"); }); };
   if (rm) rm.onclick = function () { shut(); SendMessage(go, "OnPhoto", "set|" + id + "|"); NKP.put(id, null, function () { }); };
   draw(); if (!NKP.over) { var o = new Image(); o.onload = function () { NKP.over = o; draw(); }; fetch("data/cards_over.bytes").then(function (r) { return r.blob(); }).then(function (b) { o.src = URL.createObjectURL(new Blob([b], { type: "image/png" })); }).catch(function () { }); }
  }
 },
 NaakorePhotoLoad__deps: ["$NKP"],
 NaakorePhotoLoad: function (go) { NKP.load(UTF8ToString(go)); },
 NaakorePhotoEdit__deps: ["$NKP"],
 NaakorePhotoEdit: function (go, id, cell, name, has) { NKP.edit(UTF8ToString(go), UTF8ToString(id), cell, UTF8ToString(name), !!has); },
 NaakorePhotoClear__deps: ["$NKP"],
 NaakorePhotoClear: function () { NKP.open(function (db) { if (db) try { db.transaction("p", "readwrite").objectStore("p").clear(); } catch (e) { } }); }
});
