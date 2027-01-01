# Luminar Surf — the browser test build

A phone-playable test of the Unity surf sim (stages 1–4: sets and paddling, the board, the trick list, the contests).
`rules.js` is a line-for-line port of `Assets/Luminar/Scripts/LuminarSurfRules.cs`: change one, change the other.
`knight.js` is the game's own knight, slimmed down by `Tools/art/knight_web.py`.
`boards.js` has the surfboards (keep it in step with `LuminarSurfBoards.cs`).
`index.html` draws it with three.js (r128, from cdnjs) and adds touch controls.

Play it: https://raw.githack.com/zkleppe-alt/zkleppe-alt-luminar-unity/main/Web/surf/index.html
(add `?auto=1` to watch the test bot surf).

Turn the phone sideways. Left thumb anywhere on the left half is the stick; the four buttons are RIDE (JUMP once you're up), STALL, GRAB, TRICK.
The menu has the how-to. Progress (champion trophies, best scores) is kept in the browser.

**Prizes and the house.** `prizes.js` lists the wetsuits and trophies and how each is won (the same list as `LuminarSurfPrizes.cs`);
`suit.js` is the wetsuit mesh, made by `Tools/art/knight_suit.py`. The house (suits, board rack, mantel, colours) is kept in the
browser as `surf:home`, Finals won as `surf:champ:<break>`, Barrel Dragons as `surf:slain`.

**Signature moves.** `SIGS` in `rules.js`, one per board (keep in step with `LuminarSurfRules.cs`); `sigPose` and `creatures` in
`index.html` draw them.

**Sound.** `sound.js` (keep in step with `LuminarSurfSound.cs`) plays `audio/*.mp3`, made by `Tools/audio/songs.py`. Music and sound
switches are kept in the browser as `surf:sound`. After remaking the audio, raise `V` in `sound.js`.

**Sky and road.** `sky.js` paints each break's sky (in step with `LuminarSurfSky.cs`); `road.js` is the career, its goals, ranks and
gifts (in step with `LuminarSurfRoad.cs`), kept in the browser as `surf:goal:*` and `surf:road:*`.

**His body.** `body.js` is how he moves on the board; Unity has the same, line for line, in `LuminarSurfBody.cs`: change one, change the other.

**Out at sea.** Elim Point and the Outer Bank are reached by ship (`../sail`), which opens this page with `?spot=elimpoint&from=sail`; his own ship rides at anchor in the channel, a session's gold goes back aboard with him (`sail:purse`), and 30 stars earn a sail. They're not in the Unity build yet: add them to `LuminarSurfRules.cs`, `LuminarSurfSky.cs`, `LuminarSurfRoad.cs`, `LuminarSurfPrizes.cs` and `LuminarSurfShores.cs` when the southern sea goes in.
