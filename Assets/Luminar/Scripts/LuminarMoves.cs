// The measures the knight moves by, and so the measures every level is built to (dungeons, walls, gaps).
// Build to the "build" numbers, not the limits: they leave room for a player who isn't pixel-perfect.
//
//   climb on (walk into it)  0.45 – 1.3 m high      build 0.6 – 1.2
//   vault (sprinting)        a rail or wall ≤ 1.1 m and under 1.2 m thick
//   jump and catch a ledge   1.3 – 2.9 m above the floor   build 2.0 – 2.6
//   hang, shimmy, climb up   any ledge with 1.8 m of headroom on top
//   walking jump gap         2.0 m    build ≤ 1.8
//   sprinting jump gap       3.1 m    build ≤ 2.8 (or a far ledge to catch, up to 3.4)
//   drop and hang            crouch and keep walking off an edge
//   ivy and ladders          any height; at the top he climbs over by himself
//   crouch                   1.15 m tall: build crawl spaces 1.3 m high
//   slide (Ctrl while sprinting)  about 3 m, under anything 1.3 m high
//   diving                   Space or Ctrl while swimming; about 20 s of breath. Hide things on the bottom of anything over 1.25 m deep
//   running dive             sprint into deep water: about 4 m of head-first glide
//   swimming                 water deeper than 1.25 m; climb out onto a bank or wall up to about 1.4 m above the water
//   staff vault (sprint+jump)  build gaps 5 – 6 m, the far side no more than 2 m up; mark the take-off with a crook
//   carrying                 E picks up a pot or crate, E sets it down, J / click throws (pots break; crates are too heavy to throw)
//   a fall you walk away from  up to about 6 m (no fall damage yet)
public static class LuminarMoves
{
    public const float StepUp = 0.45f;          // anything lower he just walks up (CharacterController step, plus a little)
    public const float ClimbOnMax = 1.3f;       // walk into a ledge up to this and he climbs onto it
    public const float VaultMax = 1.1f, VaultThick = 1.2f;
    public const float HangReach = 2.15f;       // hands above the feet when hanging
    public const float GrabMax = 2.9f;          // a ledge this high off the floor can be caught from a standing jump
    public const float WalkGap = 1.8f, RunGap = 2.8f;   // gaps to build
    public const float ClimbSpeed = 1.7f, ShimmySpeed = 1.3f;
    public const float Coyote = 0.12f, Buffer = 0.12f;  // seconds of forgiveness on a jump
    public const float PushToClimb = 0.12f;     // seconds of walking into a wall before he climbs it (no accidents)
    public const float PushToDrop = 0.35f;      // seconds of crouch-walking at an edge before he lowers himself over
    public const float SlideTime = 0.7f;
    public const float VaultUp = 12f, VaultSpeed = 9f;   // the staff: 2.8 m apex; 6.5 m onto a ledge 2 m up, 8.5 m to the same height
    public const float ThrowSpeed = 8f, ThrowLift = 3.2f;   // a pot thrown lands about 6 m off and breaks
    public const float SwimDepth = 1.25f;       // water this deep over his feet and he swims
    public const float SwimFloat = 1.3f;        // swimming, his feet hang this far under the surface (chest-deep, as in the browser)
    public const float Breath = 20f, UnderSpeed = 1.6f;   // seconds of air; m/s up and down under the water
    public const int DrownDamage = 5;                     // HP a second once the breath is gone
    public const float GlideDepth = 0.5f, GlideTime = 0.9f;   // the shallow dive: about 4 m, half a metre under
}
