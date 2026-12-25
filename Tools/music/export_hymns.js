// Reads the browser game's hymns (3dlumi src/engine/minstrels.js SONGS, innlife.js WORDS; read only) and writes
// Assets/Luminar/Resources/Music/hymns.json for Unity (LuminarMusic). The tunes and words are public domain.
// Usage: node export_hymns.js [path/to/3dlumi]
const fs = require('fs'), path = require('path');
const here = __dirname, repo = process.argv[2] || [path.join(here, '../../../zkleppe-alt/3dlumi'), path.join(process.env.HOME || '', '3dlumi')].find(p => fs.existsSync(path.join(p, 'src/engine/minstrels.js')));
if (!repo) { console.error("Can't find the browser repo (3dlumi): pass its path"); process.exit(1); }
const grab = (file, name) => { const s = fs.readFileSync(path.join(repo, 'src/engine', file), 'utf8'); const i = s.indexOf('const ' + name + '='); let j = s.indexOf('=', i) + 1, d = 0, k = j;
  for (; k < s.length; k++) { const c = s[k]; if (c === '[' || c === '{') d++; else if (c === ']' || c === '}') { d--; if (d === 0) { k++; break; } } }
  return Function('return ' + s.slice(j, k))(); };
const SONGS = grab('minstrels.js', 'SONGS'), WORDS = grab('innlife.js', 'WORDS');
const NOTE = n => { const m = /^([A-G])(#|b)?(\d)$/.exec(n); return 12 * (+m[3] + 1) + { C: 0, D: 2, E: 4, F: 5, G: 7, A: 9, B: 11 }[m[1]] + (m[2] === '#' ? 1 : m[2] === 'b' ? -1 : 0); };
const out = SONGS.map(s => ({ name: s.name, tempo: s.tempo, bar: s.bar, pick: s.pick, key: s.key, minor: !!s.minor,
  pitch: s.notes.map(n => n[0] ? NOTE(n[0]) : -1), beats: s.notes.map(n => n[1]), chords: s.chords,
  verse1: (WORDS[s.name] || [[], []])[0], verse2: (WORDS[s.name] || [[], []])[1] }));
const dst = path.join(here, '../../Assets/Luminar/Resources/Music'); fs.mkdirSync(dst, { recursive: true });
fs.writeFileSync(path.join(dst, 'hymns.json'), JSON.stringify({ source: '3dlumi minstrels.js SONGS + innlife.js WORDS (public domain)', songs: out }, null, 1));
out.forEach(s => { const tot = s.beats.reduce((a, b) => a + b, 0); console.log(s.name, 'beats', tot, 'bars', (tot - s.pick) / s.bar, 'chords', s.chords.length, 'lines', s.verse1.length); });
