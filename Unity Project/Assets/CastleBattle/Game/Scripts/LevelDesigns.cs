using UnityEngine;

/// <summary>
/// The 30 campaign levels. Each one has its own enemy castle, drawn as a little text map
/// (top row first, the castle faces LEFT towards the player). One character = one grid square:
///
///   K King (2 tall)        .  empty
///   WOOD   w 1x1   W 2x1 (WW)   p pillar 1x2   R roof 2x1 (RR)
///   STONE  s 1x1   S 2x1 (SS)   L 3x1 (LLL)    P pillar 1x2   Q block 2x2   A arch 2x1   o ball   b battlement   B battlement 2x1
///   METAL  m 1x1   M 2x1 (MM)   N 3x1 (NNN)    I pillar 1x2   E block 2x2
///   OTHER  g glass  G glass 2x1  i ice  d deflector  D deflector 2x2  h shield  x water barrel  c counterweight  (a = old archer spot, now a stone battlement)
///
/// Levels 1-8 use the 8x8 grid, 9-16 the 12x10 grid, 17-23 the 12x12 grid and 24-30 the 16x16 grid.
/// Change a map below to redesign a level.
/// </summary>
public static class LevelDesigns
{
    public static GridSize GridFor(int level)
    {
        if (level <= 8) return GridSize.Grid8x8;
        if (level <= 16) return GridSize.Grid12x10;
        if (level <= 23) return GridSize.Grid12x12;
        return GridSize.Grid16x16;
    }

    /// <summary>0 at level 1 .. 1 at level 30: how strong the computer is.</summary>
    public static float Strength(int level) => Mathf.Clamp01((level - 1) / 29f);

    public static readonly string[][] Maps =
    {
        // ---------------- 8 x 8 ----------------
        new[] { // 1  wooden hut
            "..WWWW..",
            "..pK.p..",
            "..pK.p..",
        },
        new[] { // 2  hut behind a fence
            ".w.WWWW.",
            ".w.pK.p.",
            ".w.pK.p.",
        },
        new[] { // 3  two-storey watchtower
            "...RR...",
            "...WW...",
            "...pp...",
            "...pp...",
            "..WWWW..",
            "..pK.p..",
            "..pK.p..",
        },
        new[] { // 4  first stone house
            "..b..b..",
            "..SSSS..",
            ".wsK.s..",
            ".wsK.s..",
        },
        new[] { // 5  stone fort with a glass lookout
            ".b.g..b.",
            ".s.SS.s.",
            ".s.sK.s.",
            ".s.sK.s.",
        },
        new[] { // 6  twin stone towers
            ".b....b.",
            ".s....s.",
            ".s.WW.s.",
            "QQ.pK.QQ",
            "QQ.pK.QQ",
        },
        new[] { // 7  iron bunker with a deflector
            "...bb...",
            "..MMMM..",
            ".dm.Km..",
            ".sm.Km..",
        },
        new[] { // 8  stone keep with battlements
            "..a..a..",
            "..SSSS..",
            "..P..P..",
            "..P..P..",
            ".SSSSSS.",
            ".s.K..s.",
            ".s.K..s.",
        },
        // ---------------- 12 x 10 ----------------
        new[] { // 9  manor with a stone turret
            "....b..b....",
            "....SSSS....",
            "....s..s....",
            "..WWWWWWWW..",
            "..p.K..p.p..",
            "..p.K..p.p..",
        },
        new[] { // 10  house behind a stone wall
            "..b.........",
            "..s...RR....",
            "..s..WWWW...",
            "..s..pK.p...",
            "d.s..pK.p.x.",
        },
        new[] { // 11  twin towers and an iron hall
            ".b........b.",
            ".s...bb...s.",
            ".s..MMMM..s.",
            ".s..m.Km..s.",
            "SS..m.Km..SS",
        },
        new[] { // 12  stone pyramid behind ice
            ".....bb.....",
            "....SSSS....",
            "...SSSSSS...",
            "..SSSSSSSS..",
            "...s.K.s.s..",
            "ii.s.K.s.s..",
        },
        new[] { // 13  tall wooden siege tower
            ".....aa.....",
            ".....WW.....",
            ".....pp.....",
            ".....pp.....",
            "....WWWW....",
            "....p..p....",
            "....p..p....",
            "..d.WWWW....",
            "..s.pK.p....",
            "..s.pK.p....",
        },
        new[] { // 14  iron bunker with glass windows
            "...BBBBBB...",
            "...g.mm.g...",
            "...MMMMMM...",
            "DD.m.K.m....",
            "DD.m.K.m....",
        },
        new[] { // 15  great wall and a hut at the back
            ".bb.........",
            ".QQ......RR.",
            ".QQ.....WWWW",
            ".QQ.....pK.p",
            ".QQ..x..pK.p",
        },
        new[] { // 16  stone fortress
            ".b........b.",
            ".s..BBBB..s.",
            ".s..SSSS..s.",
            ".s..P..P..s.",
            ".s..P..P..s.",
            ".SSSSSSSSSS.",
            ".s.m.K.m..s.",
            ".s.m.K.m..s.",
        },
        // ---------------- 12 x 12 ----------------
        new[] { // 17  iron-crowned tower
            "....bbbb....",
            "....MMMM....",
            "....m..m....",
            "....m..m....",
            "...LLLLLL...",
            "...s....s...",
            "...s....s...",
            "..LLL..LLL..",
            "..s..K..s...",
            "i.s..K..s...",
        },
        new[] { // 18  battlement walls and a roofed hall
            ".a.a........",
            ".s.s..RRRR..",
            ".s.s..WWWW.m",
            ".s.s..p.Kp.m",
            ".s.s..p.Kp.m",
        },
        new[] { // 19  arched gatehouse
            "..BB.BB.BB..",
            "..SSSSSSSS..",
            "..AA.AA.AA..",
            "..PK.P..P...",
            "..PK.P..P.x.",
        },
        new[] { // 20  stone staircase to an iron hall
            "........bbbb",
            "......SSMMMM",
            "....SSSS.K.m",
            "s.SSSSSS.K.m",
        },
        new[] { // 21  glass maze and iron vault
            "........bb..",
            "........EE..",
            "........EE..",
            "g.i.g...MMMM",
            "g.i.g...m.Km",
            "g.i.g...m.Km",
        },
        new[] { // 22  three-floor keep
            "...b.bb.b...",
            "...LLLLLL...",
            "...P....P...",
            "...P....P...",
            "..SSSSSSSS..",
            "..P..P.P.P..",
            "..P..P.P.P..",
            "..SSSSSSSS..",
            "..P.P.K..P..",
            "..P.P.K..P..",
        },
        new[] { // 23  iron fortress
            ".....BBBB..b",
            "....MMMMMM.m",
            "....g.gg.g.m",
            "....MMMMMM.m",
            "DD..m.K.m..m",
            "DD..m.K.m..m",
        },
        // ---------------- 16 x 16 ----------------
        new[] { // 24  three towers and a cottage
            ".b....bb.......b",
            ".s....SS.......s",
            ".s....ss...RR..s",
            ".s....ss..WWWW.s",
            ".s....ss..pK.p.s",
            ".s....ss..pK.p.s",
        },
        new[] { // 25  great wall and iron barracks
            "..bb.....bbbb...",
            "..QQ....NNNNNN..",
            "..QQ....m....m..",
            "..QQ....m....m..",
            "..QQ....MMMMMM..",
            "..QQ....m.K.m...",
            "..QQ....m.K.m...",
        },
        new[] { // 26  the great pyramid
            ".......bb.......",
            "......SSSS......",
            ".....SSSSSS.....",
            "....SSSSSSSS....",
            "...SSSSSSSSSS...",
            "gi.s.s.K.s.s....",
            "gi.s.s.K.s.s....",
        },
        new[] { // 27  the spire
            ".......aa.......",
            ".......MM.......",
            ".......mm.......",
            ".......mm.......",
            "......SSSS......",
            "......s..s......",
            "......s..s......",
            ".....LLLLLL.....",
            ".....s....s.....",
            ".....s....s.....",
            "....SSSSSSSS....",
            ".DD.s.K..s.s....",
            ".DD.s.K..s.s....",
        },
        new[] { // 28  iron walls and a water-guarded hall
            ".a............a.",
            ".I.....BBBB...I.",
            ".I....SSSSSS..I.",
            ".I.....xx.x...I.",
            ".I....SSSSSS..I.",
            ".I....P.K.P...I.",
            ".I....P.K.P...I.",
        },
        new[] { // 29  glass labyrinth and iron vault
            "..........BB.BB.",
            "..........EE.EE.",
            "..........EE.EE.",
            "g.i.g.i...MMMMMM",
            "g.i.g.i.DDm.K.m.",
            "g.i.g.i.DDm.K.m.",
        },
        new[] { // 30  the grand castle
            ".b.b........b.b.",
            ".s.s..BBBB..s.s.",
            ".s.s..MMMM..s.s.",
            ".s.s..m..m..s.s.",
            ".s.s..m..m..s.s.",
            ".SSSSSSSSSSSSSS.",
            ".s.s.m.K.m.s.s..",
            ".s.s.m.K.m.s.s..",
        },
    };

    struct PieceDef { public int cat, idx, w, h; public PieceDef(int c, int i, int w, int h) { cat = c; idx = i; this.w = w; this.h = h; } }

    static bool Lookup(char ch, out PieceDef d)
    {
        switch (ch)
        {
            case 'w': d = new PieceDef(0, 0, 1, 1); return true;
            case 'W': d = new PieceDef(0, 1, 2, 1); return true;
            case 'p': d = new PieceDef(0, 3, 1, 2); return true;
            case 'R': d = new PieceDef(0, 7, 2, 1); return true;
            case 's': d = new PieceDef(1, 0, 1, 1); return true;
            case 'S': d = new PieceDef(1, 1, 2, 1); return true;
            case 'L': d = new PieceDef(1, 2, 3, 1); return true;
            case 'P': d = new PieceDef(1, 3, 1, 2); return true;
            case 'Q': d = new PieceDef(1, 4, 2, 2); return true;
            case 'A': d = new PieceDef(1, 8, 2, 1); return true;
            case 'o': d = new PieceDef(1, 9, 1, 1); return true;
            case 'b': d = new PieceDef(1, 10, 1, 1); return true;
            case 'B': d = new PieceDef(1, 11, 2, 1); return true;
            case 'm': d = new PieceDef(2, 0, 1, 1); return true;
            case 'M': d = new PieceDef(2, 1, 2, 1); return true;
            case 'N': d = new PieceDef(2, 2, 3, 1); return true;
            case 'I': d = new PieceDef(2, 3, 1, 2); return true;
            case 'E': d = new PieceDef(2, 4, 2, 2); return true;
            case 'g': d = new PieceDef(3, 0, 1, 1); return true;
            case 'G': d = new PieceDef(3, 1, 2, 1); return true;
            case 'i': d = new PieceDef(3, 2, 1, 1); return true;
            case 'd': d = new PieceDef(3, 4, 1, 1); return true;
            case 'D': d = new PieceDef(3, 5, 2, 2); return true;
            case 'h': d = new PieceDef(3, 6, 1, 1); return true;
            case 'x': d = new PieceDef(3, 9, 1, 1); return true;
            case 'c': d = new PieceDef(3, 10, 1, 1); return true;
            case 'a': d = new PieceDef(1, 10, 1, 1); return true;     // archers were removed: a stone battlement instead
        }
        d = default; return false;
    }

    /// <summary>Builds the castle of a level inside a build area. Returns how many pieces were placed.</summary>
    public static int Build(int level, BuildManager bm) => BuildMap(Maps[Mathf.Clamp(level, 1, Maps.Length) - 1], bm, level);

    /// <summary>The TUTORIAL's enemy: a little wooden hut.</summary>
    public static readonly string[] TutorialMap =
    {
        "..WWWW..",
        "..pK.p..",
        "..pK.p..",
    };

    /// <summary>Builds any text map (same letters as the levels) inside a build area.</summary>
    public static int BuildMap(string[] map, BuildManager bm, int level = 0)
    {
        int rows = map.Length;
        bool mirror = !bm.faceLeft;                    // maps are drawn for the right-hand castle
        char At(int x, int y)                          // y = 0 is the bottom row
        {
            int r = rows - 1 - y;
            if (r < 0 || r >= rows) return '.';
            string line = map[r];
            int col = mirror ? bm.cols - 1 - x : x;
            return col >= 0 && col < line.Length ? line[col] : '.';
        }

        // 1. the King first, so the pieces can be built around him
        for (int y = 0; y < rows; y++)
            for (int x = 0; x < bm.cols; x++)
                if (At(x, y) == 'K') { bm.MoveKingTo(x, y, false); y = rows; break; }

        // 2. pieces, bottom row first so everything has something to stand on
        var used = new bool[bm.cols, Mathf.Max(rows, bm.rows)];
        int placed = 0;
        for (int y = 0; y < rows; y++)
            for (int x = 0; x < bm.cols; x++)
            {
                if (used[x, y]) continue;
                char ch = At(x, y);
                if (ch == '.' || ch == 'K' || !Lookup(ch, out var d)) continue;
                int px = x;                            // scanning left to right always meets a piece's left end first
                for (int i = 0; i < d.w; i++)
                    for (int j = 0; j < d.h; j++)
                    {
                        int ux = px + i, uy = y + j;
                        if (ux >= 0 && ux < bm.cols && uy < used.GetLength(1)) used[ux, uy] = true;
                    }
                if (bm.TryPlace(d.cat, d.idx, px, y)) placed++;
                else Debug.LogWarning($"[Castle Battle] Level {level}: couldn't place '{ch}' at {px},{y}");
            }
        return placed;
    }
}
