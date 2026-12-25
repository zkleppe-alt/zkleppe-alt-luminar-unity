// The contest prizes: wetsuits, trophies, and what earns them. The same list as Assets/Luminar/Scripts/LuminarSurfPrizes.cs.
(function (root) {
  // colours by zone: suit, tabard, trim, plate, skin, emblem
  var SUITS = [
    { key: "armour", name: "His armour", how: "", need: [] },
    { key: "forest", name: "The Woodsman", how: "win the Final at Thornwood", need: ["thornwood"], pal: [0x1f2a22, 0x2f6b45, 0xe9dcae, 0x8a6a42, 0xd6a47c, 0xf0e4b8] },
    { key: "royal", name: "The Royal Guard", how: "win the Final at Saltmere", need: ["saltmere"], pal: [0x222634, 0x24448c, 0xe0a934, 0x96a0b0, 0xd6a47c, 0xecbe50] },
    { key: "sunrise", name: "The Dawn Rider", how: "win the Final at Sunfall", need: ["sunfall"], pal: [0x16424c, 0xe87b3e, 0xf6e6b4, 0x33a6b0, 0xd6a47c, 0xfff0c0] },
    { key: "storm", name: "The Stormbreaker", how: "win the Final at Mistral", need: ["mistral"], pal: [0x14171e, 0x3b4556, 0xa8dcf0, 0x5d6b80, 0xd6a47c, 0xf2fbff] },
    { key: "dragon", name: "The Dragon Slayer", how: "win all four Finals", need: ["thornwood", "saltmere", "sunfall", "mistral"], spines: true, pal: [0x1a1214, 0x8c1f1c, 0xe0a934, 0x2a1c1c, 0xd6a47c, 0xffc94a] },
    { key: "king", name: "The King's Guard", how: "earn all 24 stars", need: [], flag: "surf:road:24", pal: [0xf2ead8, 0xc9962e, 0x7a1f2b, 0xf0cf6a, 0xd6a47c, 0x7a1f2b] }
  ];
  var TROPHIES = [
    { key: "acorn", name: "The Thornwood Acorn", how: "win the Final at Thornwood", need: ["thornwood"] },
    { key: "conch", name: "The Saltmere Conch", how: "win the Final at Saltmere", need: ["saltmere"] },
    { key: "sun", name: "The Sunfall Sun", how: "win the Final at Sunfall", need: ["sunfall"] },
    { key: "gull", name: "The Mistral Gull", how: "win the Final at Mistral", need: ["mistral"] },
    { key: "fang", name: "The Dragon's Fang", how: "slay the Barrel Dragon ten times", slain: 10 },
    { key: "barrel", name: "The Golden Barrel", how: "win all four Finals", need: ["thornwood", "saltmere", "sunfall", "mistral"] }
  ];
  // won: has(break) → champion there?, slain: dragons so far
  function earned(p, has, slain, flag) { if (p.flag) return !!(flag && flag(p.flag)); if (p.slain) return slain >= p.slain; return p.need.every(has); }
  function suit(k) { for (var i = 0; i < SUITS.length; i++) if (SUITS[i].key === k) return SUITS[i]; return SUITS[0]; }
  root.SurfPrizes = { SUITS: SUITS, TROPHIES: TROPHIES, earned: earned, suit: suit };
})(typeof window !== "undefined" ? window : global);
