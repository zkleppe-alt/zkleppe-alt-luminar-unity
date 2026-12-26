// Zak's arms of Luminar (3dlumi/src/engine/heraldry.js, read only) for the phone: Web/forge/arms_art.js.   node Tools/art/arms.js [path/to/3dlumi]
const fs = require("fs"), path = require("path"), root = path.join(__dirname, "../.."), src = process.argv[2] || path.join(root, "../zkleppe-alt/3dlumi");
const l = fs.readFileSync(path.join(src, "src/engine/heraldry.js"), "utf8").split("\n").find(x => x.startsWith("  const D=")), D = JSON.parse(l.slice(10).replace(/;\s*$/, ""));
fs.writeFileSync(path.join(root, "Web/forge/arms_art.js"), "// written by Tools/art/arms.js from Zak's own arms of Luminar (3dlumi heraldry.js), unchanged: colour masks and the shield's outline\nwindow.ARMS_ART = " + JSON.stringify(D) + ";\n");
