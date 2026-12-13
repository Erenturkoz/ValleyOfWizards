/* Shared helpers for the static mockups: scale-to-fit, SVG icon sprite, fake data. */
(function () {
  const SP = '../../../../Assets/_Project/UI/Icons/Spells/';
  const sprite = `<svg xmlns="http://www.w3.org/2000/svg" style="display:none">
  <symbol id="i-fire" viewBox="0 0 24 24"><path d="M12 2c1 4 5 6 5 11a5 5 0 0 1-10 0c0-2 1-3 2-4 0 2 1 3 2 3 0-4-1-6 1-10z"/></symbol>
  <symbol id="i-frost" viewBox="0 0 24 24"><path d="M12 2v20M3.300 7l17.400 10M3.300 17 20.700 7M9 3.500l3 2.500 3-2.500M9 20.500l3-2.500 3 2.500" stroke="currentColor" stroke-width="2.200" fill="none" stroke-linecap="round"/></symbol>
  <symbol id="i-storm" viewBox="0 0 24 24"><path d="M13 1 4 14h6l-2 9 10-14h-6z"/></symbol>
  <symbol id="i-water" viewBox="0 0 24 24"><path d="M12 2s7 7.5 7 12.5a7 7 0 0 1-14 0C5 9.500 12 2 12 2z"/></symbol>
  <symbol id="i-earth" viewBox="0 0 24 24"><path d="m12 3 8 5v8l-8 5-8-5V8z"/></symbol>
  <symbol id="i-lock" viewBox="0 0 24 24"><path d="M7 10V7a5 5 0 0 1 10 0v3h2v12H5V10zm2 0h6V7a3 3 0 0 0-6 0z"/></symbol>
  <symbol id="i-crown" viewBox="0 0 24 24"><path d="m2 7 5 4 5-7 5 7 5-4-2 12H4z"/></symbol>
  <symbol id="i-check" viewBox="0 0 24 24"><path d="m9 17-5-5 2-2 3 3 8-8 2 2z"/></symbol>
  <symbol id="i-skull" viewBox="0 0 24 24"><path d="M12 2a8 8 0 0 0-8 8c0 3 1.500 5 3 6v4h2v-2h1v2h4v-2h1v2h2v-4c1.500-1 3-3 3-6a8 8 0 0 0-8-8zM8.500 9.500a2 2 0 1 1 0 4 2 2 0 0 1 0-4zm7 0a2 2 0 1 1 0 4 2 2 0 0 1 0-4z"/></symbol>
  <symbol id="i-shield" viewBox="0 0 24 24"><path d="M12 2 4 5v6c0 5 3.500 9 8 11 4.500-2 8-6 8-11V5z"/></symbol>
  <symbol id="i-heart" viewBox="0 0 24 24"><path d="M12 21S3 14.500 3 8.500A4.500 4.500 0 0 1 12 6a4.500 4.500 0 0 1 9 2.500C21 14.500 12 21 12 21z"/></symbol>
  <symbol id="i-plus" viewBox="0 0 24 24"><path d="M10 4h4v6h6v4h-6v6h-4v-6H4v-4h6z"/></symbol>
  <symbol id="i-slow" viewBox="0 0 24 24"><path d="M12 3v18M4 7.500l16 9M4 16.500l16-9" stroke="currentColor" stroke-width="2.500" fill="none"/></symbol>
  <symbol id="i-burn" viewBox="0 0 24 24"><path d="M12 2c1 4 5 6 5 11a5 5 0 0 1-10 0c0-2 1-3 2-4 0 2 1 3 2 3 0-4-1-6 1-10z"/></symbol>
  <symbol id="i-user" viewBox="0 0 24 24"><path d="M12 12a5 5 0 1 0 0-10 5 5 0 0 0 0 10zm0 2c-5 0-9 2.500-9 6v2h18v-2c0-3.500-4-6-9-6z"/></symbol>
  <symbol id="i-link" viewBox="0 0 24 24"><path d="M10 14a4 4 0 0 0 5.700 0l3-3a4 4 0 0 0-5.700-5.700l-1 1 1.400 1.400 1-1a2 2 0 0 1 2.900 2.900l-3 3a2 2 0 0 1-2.900 0zm4-4a4 4 0 0 0-5.700 0l-3 3a4 4 0 0 0 5.700 5.700l1-1-1.400-1.400-1 1a2 2 0 0 1-2.900-2.900l3-3a2 2 0 0 1 2.900 0z"/></symbol>
  <symbol id="i-steam" viewBox="0 0 24 24"><circle cx="15.500" cy="8.500" r="4.500" fill="none" stroke="currentColor" stroke-width="2"/><path d="m3 14 5 2m-1 4a3 3 0 1 0 0-6 3 3 0 0 0 0 6z" stroke="currentColor" stroke-width="2" fill="none"/></symbol>
  <symbol id="wizard" viewBox="0 0 200 420"><path d="M100 8 60 120h80z"/><path d="M30 135q70 30 140 0l-8-14q-62 22-124 0z"/><path d="M62 128h76l14 150 22 110H26l22-110z"/><circle cx="100" cy="150" r="26"/><rect x="164" y="40" width="9" height="360" rx="4"/><circle cx="168" cy="30" r="15"/></symbol>
  </svg>`;
  document.addEventListener('DOMContentLoaded', () => {
    const d = document.createElement('div'); d.innerHTML = sprite; document.body.prepend(d.firstChild);
    document.querySelectorAll('[data-ico]').forEach(e => { e.innerHTML = ico(e.dataset.ico); });
    fit();
  });
  function fit() {
    const s = document.querySelector('.stage'); if (!s) return;
    const k = Math.min(innerWidth / 1920, innerHeight / 1080);
    s.style.transform = 'scale(' + k + ')';
  }
  addEventListener('resize', fit);
  window.ico = (n, c) => `<svg class="ico ${c || ''}"><use href="#i-${n}"/></svg>`;
  window.spell = n => SP + n + '.png';
  window.CLASSES = {
    fire:  { name: 'Ateş',    en: 'Fire',  ico: 'fire',  tag: 'Alan baskısı, yıkıcı güç',   spells: ['FireBolt', 'Meteor', 'LavaPool', 'Blast'] },
    frost: { name: 'Buz',     en: 'Frost', ico: 'frost', tag: 'Nişan al, yavaşlat, kır',    spells: ['IceLance', 'IceShards', 'Blizzard', 'GlacialAge'] },
    storm: { name: 'Fırtına', en: 'Storm', ico: 'storm', tag: 'Sürükle, savur, zincirle',   spells: ['Lightning', 'Spark', 'Tornado', 'WindBlast'] },
    water: { name: 'Su',      en: 'Water', ico: 'water', tag: 'Akıntıyla yeniden konumla',  soon: true },
    earth: { name: 'Toprak',  en: 'Earth', ico: 'earth', tag: 'Ağır vuruş, dar geçit',      soon: true }
  };
  /* 8 fake players. me = local player. hak = stocks left (of 3). */
  window.PLAYERS = [
    { n: 'Kuzgun',   c: 'storm', lv: 9, k: 11, d: 4, hak: 2, ping: 38,  host: 1, ready: 1 },
    { n: 'Defne',    c: 'frost', lv: 8, k: 9,  d: 3, hak: 2, ping: 22,  me: 1, ready: 1 },
    { n: 'Tolga_Alev', c: 'fire', lv: 8, k: 8, d: 5, hak: 1, ping: 51,  ready: 1 },
    { n: 'Işıl',     c: 'frost', lv: 7, k: 6,  d: 5, hak: 1, ping: 64,  ready: 0 },
    { n: 'Bora',     c: 'storm', lv: 7, k: 5,  d: 6, hak: 0, ping: 47,  dead: 1, ready: 1 },
    { n: 'Selin',    c: 'fire',  lv: 6, k: 4,  d: 6, hak: 1, ping: 31,  ready: 1 },
    { n: 'Yiğit',    c: 'frost', lv: 5, k: 3,  d: 7, hak: 0, ping: 88,  dead: 1, ready: 0 },
    { n: 'Çınar',    c: 'fire',  lv: 4, k: 2,  d: 8, hak: 0, ping: 120, dead: 1, ready: 1 }
  ];
  window.slotHtml = (o) => {
    // o: {k,icon,state:'ready|cd|locked|idle', p (0-100 remaining), t, cls, ult, lv, size, round}
    const st = o.state || 'idle';
    return `<div class="slot ${st} ${o.cls || ''} ${o.ult ? 'ult' : ''} ${o.round ? 'round' : ''}" style="--s:${o.size || 84}px">
      ${o.ult ? `<div class="ultmark">${ico('crown')}</div>` : ''}
      <div class="fr"><div class="in">
        ${st === 'locked' ? `<div class="lk">${ico('lock')}<span>Sv ${o.lv || 5}</span></div>` : `<img src="${spell(o.icon)}" alt="">`}
        ${st === 'cd' ? `<div class="cdv" style="--p:${o.p}"></div><div class="cdt num">${o.t}</div>` : ''}
      </div></div>
      <div class="key">${o.k}</div></div>`;
  };
  window.killFeedHtml = () => {
    const rows = [
      { a: 'Defne', b: 'Çınar', s: 'IceLance', c: 'frost', me: 1 },
      { a: 'Kuzgun', b: 'Bora', s: 'Lightning', c: 'storm' },
      { a: 'Tolga_Alev', b: 'Yiğit', s: 'Meteor', c: 'fire' },
      { a: 'Selin', b: 'Defne', s: 'LavaPool', c: 'fire', me: 1, died: 1 }
    ];
    return rows.map(r => `<div class="kf c-${r.c} ${r.me ? 'me' : ''}" style="opacity:${r.died ? .6 : 1}">
      <span class="n">${r.a}</span><img class="sp" src="${spell(r.s)}" alt=""><span class="n">${r.b}</span>${r.died ? ico('skull', 'skull') : ''}</div>`).join('');
  };
  window.arenaBg = (extra) => `<div class="arena">
    <div class="pillar" style="left:210px;height:420px"></div><div class="pillar" style="left:640px;height:300px"></div>
    <div class="pillar" style="right:210px;height:420px"></div><div class="pillar" style="right:640px;height:300px"></div>
    <div class="torch" style="left:236px;top:300px"></div><div class="torch" style="right:236px;top:300px"></div>
    <svg class="silhouette c-fire" viewBox="0 0 200 420" style="left:1060px;top:360px;width:90px;fill:#1a1220;filter:drop-shadow(0 0 14px #ff782e88)"><use href="#wizard"/></svg>
    <svg class="silhouette" viewBox="0 0 200 420" style="left:420px;top:410px;width:70px;fill:#150f1c;filter:drop-shadow(0 0 12px #a678f288)"><use href="#wizard"/></svg>
    ${extra || ''}</div>`;
})();
