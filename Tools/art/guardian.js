// The arena's guardian: the browser game's own sculpted Iron Wraith (3dlumi, read only), as it is. Written to Web/arena/guardian.js.
//   node Tools/art/guardian.js [path/to/3dlumi]        (another guardian: change KEY; 'b0' the Shadow Imp ... 'b9' the Void Champion)
const fs = require("fs"), path = require("path"), root = path.join(__dirname, "../.."), KEY = "b1", src = process.argv[2] || path.join(root, "../zkleppe-alt/3dlumi"), rd = f => fs.readFileSync(path.join(src, f), "utf8");
const D = new Function(rd("models/boss_models.js") + ";return BOSS_DATA")(), one = {}; one[KEY] = D[KEY];
fs.writeFileSync(path.join(root, "Web/arena/guardian.js"), "// written by Tools/art/guardian.js: 3dlumi's models/boss_models.js (" + KEY + " alone), src/engine/bossart.js and bosses3d.js, unchanged\nvar BOSS_DATA=" + JSON.stringify(one) + ";\n" + rd("src/engine/bossart.js") + "\n" + rd("src/engine/bosses3d.js") + "\nwindow.GUARDIAN_MAKE = function (town) { return BOSS3D.make(town, 6); };\n");
