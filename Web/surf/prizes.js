// The contest prizes: wetsuits, trophies, and what earns them. The same list as Assets/Luminar/Scripts/LuminarSurfPrizes.cs.
(function (root) {
  // colours by zone: suit, tabard, trim, plate, skin, emblem
  var SUITS = [
    { key: "armour", name: "His armour", how: "", need: [] },
    { key: "forest", name: "The Woodsman", how: "win the Final at Thornwood", need: ["thornwood"], pal: [0x1f2a22, 0x2f6b45, 0xe9dcae, 0x8a6a42, 0xd6a47c, 0xf0e4b8] },
    { key: "royal", name: "The Royal Guard", how: "win the Final at Saltmere", need: ["saltmere"], pal: [0x222634, 0x24448c, 0xe0a934, 0x96a0b0, 0xd6a47c, 0xecbe50] },
    { key: "sunrise", name: "The Dawn Rider", how: "win the Final at Sunfall", need: ["sunfall"], pal: [0x16424c, 0xe87b3e, 0xf6e6b4, 0x33a6b0, 0xd6a47c, 0xfff0c0] },
    { key: "storm", name: "The Stormbreaker", how: "win the Final at Mistral", need: ["mistral"], pal: [0x14171e, 0x3b4556, 0xa8dcf0, 0x5d6b80, 0xd6a47c, 0xf2fbff] },
    { key: "elim", name: "The Seventy Palms", how: "win the Final at Elim Point", need: ["elimpoint"], pal: [0x14484a, 0x2fa08a, 0xf4e2a4, 0x3f7a4a, 0xd6a47c, 0xfff0c0] },
    { key: "abyss", name: "The Far Rider", how: "win the Final at the Outer Bank", need: ["outerbank"], pal: [0x0c1a34, 0x1f3f7a, 0xf0b88a, 0x5a6a9a, 0xd6a47c, 0xffd8b0] },
    { key: "dragon", name: "The Dragon Slayer", how: "win the Finals at the four home breaks", need: ["thornwood", "saltmere", "sunfall", "mistral"], spines: true, pal: [0x1a1214, 0x8c1f1c, 0xe0a934, 0x2a1c1c, 0xd6a47c, 0xffc94a] },
    { key: "king", name: "The King's Guard", how: "earn 24 stars", need: [], flag: "surf:road:24", pal: [0xf2ead8, 0xc9962e, 0x7a1f2b, 0xf0cf6a, 0xd6a47c, 0x7a1f2b] },
    // his liveries as wetsuits, each with its own helm (forge/wraps.js). Free to wear while they're being tried; not in the Unity list yet
    { key: "w_azure", wrap: "azure", name: "The Luminar Knight", how: "", need: [], pal: [0x1b2748, 0x24489a, 0xe0a934, 0x9aa6b8, 0xd6a47c, 0xf0c850] },
    { key: "w_glory", wrap: "glory", name: "The Armor of God", how: "", need: [], light: true, pal: [0xf4f1e8, 0xe9e2cf, 0xe0ac3a, 0xffffff, 0xd6a47c, 0xf0b93a] },
    { key: "w_robby", wrap: "robby", name: "Robby's Demise", how: "", need: [], pal: [0x1d1719, 0x7d1c1f, 0xb02a2c, 0xe6d3a8, 0x4a4650, 0x7d1c1f] },
    { key: "w_sable", wrap: "sable", name: "The Sable Owl", how: "", need: [], pal: [0x17151a, 0x2a262e, 0xb9c0ca, 0x7a6257, 0x5d4a42, 0x8fd0ee] },
    { key: "w_crimson", wrap: "crimson", name: "Crimson Laurel", how: "", need: [], pal: [0x2a1a1c, 0xa3242a, 0xd9a53c, 0xb4b8c0, 0xd6a47c, 0xf0c050] },
    { key: "w_forest", wrap: "forest", name: "Forest Stag", how: "", need: [], pal: [0x24301f, 0x2f6d3c, 0xc99a3e, 0x8c6a34, 0xd6a47c, 0xdcc070] },
    { key: "w_argent", wrap: "argent", name: "Argent Wing", how: "", need: [], pal: [0x1f2a55, 0x2d49a0, 0xe0b04a, 0xc9ced8, 0xd6a47c, 0xf0cc60] },
    { key: "w_gilt", wrap: "gilt", name: "Sunfall Gilt", how: "", need: [], pal: [0x3a2416, 0xc2872a, 0xf0c456, 0x8c2338, 0xd6a47c, 0xfbe08a] },
    { key: "w_stormward", wrap: "stormward", name: "Stormward", how: "", need: [], pal: [0x1a2140, 0x27357a, 0x9fd6f4, 0x9098aa, 0xd6a47c, 0x7fe4ff] },
    { key: "w_fallen", wrap: "fallen", name: "The Fallen", how: "", need: [], pal: [0x141216, 0x2a2228, 0xa3232a, 0x4a464e, 0x3c3a42, 0x2a2228] },
    { key: "w_champion", wrap: "champion", name: "The Lion Champion", how: "", need: [], pal: [0x3a1a1a, 0xf0ead8, 0xd6a03a, 0xa82a2a, 0xd6a47c, 0xe6b040] },
    { key: "w_ranger", wrap: "ranger", name: "Ranger of the Fold", how: "", need: [], pal: [0x2c2418, 0x5a6a34, 0xc79a3c, 0x6b4526, 0xa8783a, 0xd8b858] },
    { key: "w_deepwater", wrap: "deepwater", name: "Deepwater", how: "", need: [], pal: [0x12343c, 0x1c7c84, 0xe6dccb, 0xcfc3b4, 0xd6a47c, 0x6fe0e0] },
    { key: "w_gideon", wrap: "gideon", name: "Gideon's Three Hundred", how: "", need: [], pal: [0x3a1614, 0xb0262a, 0xd8a848, 0xb8893a, 0xd6a47c, 0xf0c860] },
    { key: "w_wyrm", wrap: "wyrm", name: "The Wyrm Slayer", how: "", need: [], pal: [0x1c1a1e, 0x3a3640, 0xe0a030, 0xa8252a, 0x4a464e, 0x58e0a8] },
    { key: "w_guardian", wrap: "guardian", name: "The Bear Guardian", how: "", need: [], pal: [0x2c1c12, 0x8a4a22, 0xc9a040, 0x7a808a, 0xd6a47c, 0xe8c060] },
    { key: "w_winter", wrap: "winter", name: "The Winter Wolf", how: "", need: [], pal: [0x2a3140, 0x8d95a2, 0xe8e2d4, 0x8a5a30, 0xd6a47c, 0x3a5aa8] }
  ];
  var TROPHIES = [
    { key: "acorn", name: "The Thornwood Acorn", how: "win the Final at Thornwood", need: ["thornwood"] },
    { key: "conch", name: "The Saltmere Conch", how: "win the Final at Saltmere", need: ["saltmere"] },
    { key: "sun", name: "The Sunfall Sun", how: "win the Final at Sunfall", need: ["sunfall"] },
    { key: "gull", name: "The Mistral Gull", how: "win the Final at Mistral", need: ["mistral"] },
    { key: "palm", name: "The Elim Palm", how: "win the Final at Elim Point", need: ["elimpoint"] },
    { key: "whale", name: "The Outer Bank Whale", how: "win the Final at the Outer Bank", need: ["outerbank"] },
    { key: "fang", name: "The Dragon's Fang", how: "slay the Barrel Dragon ten times", slain: 10 },
    { key: "barrel", name: "The Golden Barrel", how: "win the Finals at the four home breaks", need: ["thornwood", "saltmere", "sunfall", "mistral"] }
  ];
  // won: has(break) → champion there?, slain: dragons so far
  function earned(p, has, slain, flag) { if (p.flag) return !!(flag && flag(p.flag)); if (p.slain) return slain >= p.slain; return p.need.every(has); }
  function suit(k) { for (var i = 0; i < SUITS.length; i++) if (SUITS[i].key === k) return SUITS[i]; return SUITS[0]; }
  root.SurfPrizes = { SUITS: SUITS, TROPHIES: TROPHIES, earned: earned, suit: suit };
})(typeof window !== "undefined" ? window : global);
