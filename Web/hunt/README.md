# The hunt, on a phone

A small playable test of Luminar's hunt, campfire and cooking. Open `index.html` through a web server (or a githack link), phone on its side.

- `rules.js`: the rules alone (senses, wind, arrows, the pan, Esau's marks). `Assets/Luminar/Scripts/LuminarHuntRules.cs` is the same thing in C#; change one, change the other. With the same random numbers they give the same hunt to six decimal places.
- `game.js`: the wood, the knight, the camera, the buttons, the fire and its page.
- `beasts.js`: the animals, trees, bow, arrows and fire. `animals.js`: the stag and doe (Quaternius, CC0), made by `Tools/art/animals.py`.
- `sound.js`: every sound, made in code. The knight is the surf test's (`../surf/knight.js`).
