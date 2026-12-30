// One place for the world's scale. The browser game measures in tiles; Unity measures in metres.
// The art bible (The look of Hearthvale) uses 1 unit = 1 m with a 1.8 m knight, so every
// source number from the browser game is written in tiles and multiplied by Tile here.
//
// Why 1.5 m per tile: the browser chapel walk is 2.37 tiles/s. At 1.5 m that is 3.6 m/s walking
// and 5.4 m/s sprinting (a brisk game pace); at 2 m it would be 4.7 and 7.2 m/s, which feels rushed.
// Chapel corridors become 1.5 m wide, enough for the bible's 1.25 m doors.
// Change Tile and everything (speeds, reach, rolls, jumps, maps) scales together.
public static class LuminarScale
{
    public const float Tile = 1.5f;          // metres per browser tile
    public const float Stature = 0.92f;      // how much of his full size the player's knight stands (his new armor lengthened his legs, and he towered over everyone): a little above most, a few are taller, Sir Joshua tallest of all
    public const float KnightHeight = 1.8f;  // art bible: top of helmet, not the plume
    public const float ActorRadius = 0.4f;   // browser 0.28 tile, rounded for a 1.8 m body
}
