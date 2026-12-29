#!/usr/bin/env bash
# Checks what this repository adds to the page of reversigo: wwwroot/check-setting.js.
set -euo pipefail
ROOT=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)
command -v node >/dev/null || { echo 'check-setting: Node.js is required' >&2; exit 1; }
node - "$ROOT/ReversiAspDotNetCore/wwwroot" <<'JS'
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');

const PAGE = process.argv[2];
const KEY = 'appSetting-aspdotnetcore';
const html = fs.readFileSync(path.join(PAGE, 'index.html'), 'utf8');

// Runs check-setting.js with one saved value and returns what is saved afterwards.
function check(saved) {
  const stored = new Map(saved === undefined ? [] : [[KEY, saved], ['record-aspdotnetcore', 'kept']]);
  const context = vm.createContext({
    localStorage: {
      getItem: (key) => (stored.has(key) ? stored.get(key) : null),
      setItem: (key, value) => stored.set(key, String(value)),
      removeItem: (key) => stored.delete(key),
    },
  });
  for (const file of ['js/ReversiSetting.js', 'js/markup.js', 'check-setting.js']) {
    vm.runInContext(fs.readFileSync(path.join(PAGE, file), 'utf8'), context);
  }
  if (saved !== undefined) assert.equal(stored.get('record-aspdotnetcore'), 'kept');
  return stored.get(KEY);
}
const checked = (setting) => JSON.parse(check(JSON.stringify(setting)));

// The script runs before the page starts, and the page speaks the names of this server.
const start = "Reversi.start('#reversi', { storage: 'aspdotnetcore', dialect: 'legacy', features: ['resume', 'redraw', 'undo', 'Moves', 'GameResult', 'Type3'] });";
assert.equal(html.split('Reversi.start(').length, 2);
assert.ok(html.includes(start));
assert.ok(html.indexOf('./js/func.js') < html.indexOf('./check-setting.js'));
assert.ok(html.indexOf('./check-setting.js') < html.indexOf(start));
assert.ok(html.includes('content="https://reversiaspdotnetcore.onrender.com/images/preview.png"'));

// Settings with a theme of the menu stay as they are.
const themes = fs.readdirSync(path.join(PAGE, 'css', 'theme'));
assert.equal(themes.length, 17);
for (const Theme of themes) {
  const saved = JSON.stringify({ Mode: 1, MasuCnt: 16, Theme });
  assert.equal(check(saved), saved);
}
assert.equal(check(undefined), undefined);

// Any other theme becomes the default one, and the other settings stay.
for (const Theme of ['"><img src=x onerror=alert(1)>', '"]', '../../evil', 'cerulean', 'Ceru', '', 'submit', '0', null, 1, ['Cosmo'], {}]) {
  assert.deepEqual(checked({ Mode: 1, MasuCnt: 16, Theme }), { Mode: 1, MasuCnt: 16, Theme: 'Cerulean' });
}

// Settings that cannot be read are removed, so the page starts with the defaults.
for (const saved of ['{broken', '', 'null', '1', '"text"', '[]']) assert.equal(check(saved), undefined, saved);

// The page before this one saved the names of the server, and the chosen values as text.
const DEFAULTS = {
  Mode: 0, Type: 2, Player: 1, Assist: 1, GameSpd: 1, EndAnim: 1, MasuCntMenu: 1, MasuCnt: 8,
  PlayCpuInterVal: 500, PlayDrawInterVal: 50, EndDrawInterVal: 100, EndInterVal: 500, Theme: 'Cerulean',
  PlayerColor1: '#000000', PlayerColor2: '#ffffff', BackGroundColor: '#00ff00', BorderColor: '#000000',
};
assert.deepEqual(checked({
  mMode: '1', mType: '0', mPlayer: '2', mAssist: '0', mGameSpd: '2', mEndAnim: '0', mMasuCntMenu: '0', mMasuCnt: 6,
  mPlayCpuInterVal: 1000, mPlayDrawInterVal: 100, mEndDrawInterVal: 100, mEndInterVal: 500, mTheme: 'Darkly',
  mPlayerColor1: '#112233', mPlayerColor2: '#ffffff', mPlayerColor3: '#0000FF', mPlayerColor4: '#FF0000',
  mBackGroundColor: '#00aa00', mBorderColor: '#333333',
}), {
  Mode: 1, Type: 0, Player: 2, Assist: 0, GameSpd: 2, EndAnim: 0, MasuCntMenu: 0, MasuCnt: 6,
  PlayCpuInterVal: 1000, PlayDrawInterVal: 100, EndDrawInterVal: 100, EndInterVal: 500, Theme: 'Darkly',
  PlayerColor1: '#112233', PlayerColor2: '#ffffff', BackGroundColor: '#00aa00', BorderColor: '#333333',
});
// Values that are missing or of the wrong kind become the defaults.
assert.deepEqual(checked({ mMode: '1' }), { ...DEFAULTS, Mode: 1 });
assert.deepEqual(checked({ mMode: 'two', mType: '', mPlayer: null, mAssist: {}, mPlayerColor1: 5, mTheme: '../../evil' }), DEFAULTS);
// Once converted, they stay as they are.
const converted = check(JSON.stringify({ mMode: '1', mTheme: 'Cosmo' }));
assert.equal(check(converted), converted);
console.log('check-setting: test ok');
JS
