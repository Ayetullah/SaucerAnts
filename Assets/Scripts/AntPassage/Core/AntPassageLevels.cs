using System;
using static SaucerAnts.AntPassagePuzzle;

namespace SaucerAnts
{
    internal static class AntPassageLevels
    {
        private const int FirstArchivedSpecimen = 40;
        internal enum Habitat { Stone, Canopy, Water, Meadow, Burrow }
        internal enum Outline { Natural, Tail, Legs, Shell, Scales }
        internal enum FigureTheme
        {
            Animal, UnitedStates, Germany, Ireland, Cottage, Strawberry, Lighthouse, Pizza,
            Rocket, Cupcake, Gift, Camera, Sailboat, MushroomHouse
        }
        internal readonly struct Definition
        {
            internal readonly int Specimen;
            internal readonly string LayerOrder, Yard, Artwork;
            internal readonly FigureTheme Theme;
            private readonly int[] exitCells, colorCapacity, colorOffsets;
            internal ReadOnlySpan<int> ExitCells => exitCells;
            internal ReadOnlySpan<int> ColorCapacity => colorCapacity;
            internal ReadOnlySpan<int> ColorOffsets => colorOffsets;
            internal readonly int TotalGrains;
            private readonly BoardObstacle[] obstacles;
            internal ReadOnlySpan<BoardObstacle> Obstacles => obstacles;
            internal readonly ulong FullFigure;

            internal Definition(int specimen, string layerOrder, string layout, string artwork = null,
                BoardObstacle[] obstacles = null)
            {
                Specimen = specimen;
                LayerOrder = layerOrder;
                Artwork = artwork;
                Theme = FigureTheme.Animal;
                this.obstacles = obstacles == null ? Array.Empty<BoardObstacle>() : (BoardObstacle[])obstacles.Clone();
                exitCells = new int[layerOrder.Length];
                colorCapacity = new int[exitCells.Length];
                colorOffsets = new int[exitCells.Length];

                char[] yard = layout.ToCharArray();
                for (int cell = 0; cell < yard.Length; cell++)
                {
                    char symbol = yard[cell];
                    if (symbol == Empty) continue;
                    int color = AntColors.IndexOf(char.ToUpperInvariant(symbol));
                    if (char.IsLower(symbol))
                    {
                        exitCells[color] = cell;
                        yard[cell] = Empty;
                    }
                    else colorCapacity[color]++;
                }
                Yard = new string(yard);

                int total = 0;
                for (int color = 0; color < colorCapacity.Length; color++)
                {
                    colorOffsets[color] = total;
                    total += colorCapacity[color];
                }
                TotalGrains = total;
                FullFigure = (1UL << total) - 1;
            }

            internal Definition(int specimen, Definition board, FigureTheme theme)
            {
                this = board;
                Specimen = specimen;
                Theme = theme;
                Artwork = null;
            }

            internal string FlagPalette => Theme switch
            {
                FigureTheme.UnitedStates => "RAN",
                FigureTheme.Germany => "KRL",
                FigureTheme.Ireland => "GAP",
                _ => null
            };

            internal char DisplayColor(char color)
            {
                string palette = FlagPalette;
                if (palette == null) return color;
                int index = AntColors.IndexOf(color);
                return (uint)index < palette.Length ? palette[index] : color;
            }
        }

        private static readonly string[] FigureNames =
        {
            "Puppy", "Kitten", "Lamb", "Koala Joey", "Pony Foal", "Rabbit",
            "Squirrel", "Fawn", "Red Panda", "Shrew", "Hedgehog", "Robin",
            "Ladybug", "Hummingbird", "Lovebird", "Guinea Pig", "Chick", "Gosling",
            "Butterfly", "Dragonfly", "Goat Kid", "Snail", "Alpaca", "Hippo Calf",
            "Raccoon", "Panda Cub", "Otter", "Hamster", "Elephant Calf", "Chinchilla",
            "Swallow", "Magpie", "Wren", "Mole", "Field Mouse", "Penguin Chick",
            "Seal Pup", "Calf", "Duckling", "Capybara",
            "Strawberry", "Watering Can", "Toy Truck"
        };

        // Read each yard from top to bottom. Lowercase symbols mark exits and uppercase symbols mark ants.
        // LayerOrder lists the picture colors from outside to inside.
        private static readonly Definition[] Specimens =
        {
            // 1. Puppy
            new(0, "PMY",
                "..MMPP.." + ".PPMMYYY" + ".pPPYYYY" +
                "MPMMYY.Y" + "PMPMMmYP" + "MPPPYMYP" +
                ".PPPYYPP" + "MPPPYyPP" + "MMPP.YYP", artwork: "puppy"),

            // 2. Kitten
            new(1, "PMY",
                "PYPY.YYP" + "PPPPPYYY" + "PpPPPPYP" +
                "MMPMM..P" + "MPPYMm.." + "MMMYYMMM" +
                "MMPYP..M" + ".YY.PyPP" + "YYYYPPPP", artwork: "kitten"),

            // 3. Lamb
            new(2, "PMY",
                "YPYY..YY" + "YPYYMMYY" + "MpYYYMPP" +
                "MMM.MMPP" + "PPM.PmPP" + "PP...PPY" +
                "PPPMPMMY" + "PPPMPyYY" + "..MPPPPY", artwork: "lamb"),

            // 4. Koala Joey
            new(3, "YPM",
                "Y.YPPPPY" + "PYPYYYY." + "Pp.MPPMY" +
                "MMP.P.M." + ".YPMYmYM" + "MPPPY.YP" +
                "PPYYPYMP" + "YPMPPyP." + "PPMMMMMP", artwork: "koala-joey"),

            // 5. Pony Foal
            new(4, "PMRY",
                "PMPMM..." + "MPpPm..." + "MMPMPPRR" +
                "PPYYyYYY" + "MMRYRRRr" + "PPMMYYRR" +
                "..MPYRYY" + "..MPRRYY" + "..MPRYRR", artwork: "pony-foal",
                obstacles: new[] { BoardObstacle.HiddenAt(29) }),

            // 6. Rabbit
            new(5, "MPYR",
                "PPMMMMmP" + "MMPPMMMP" + "PRYpPPPM" +
                "MRYMPRRR" + "PRYMPR.R" + "M.RRRY.Y" +
                "P.YYYR.r" + "..yYRY.Y" + "..YYYR..", artwork: "rabbit"),

            // 7. Squirrel
            new(6, "RYPM",
                "...YRRYR" + ".y.YRYRY" + ".RYRYR.." +
                "RrRYRRY." + "RYYYRYY." + "MPMMPPM." +
                "MMPPmMP." + "MPMMPMpP" + "PMPPMPMP", artwork: "squirrel"),

            // 8. Fawn
            new(7, "RMPYV",
                "Y...RMRR" + "YY...PpR" + "yY.mPPPM" +
                "VVVMMPPR" + "YVVYMPPR" + "VYvVMPPM" +
                "YVY.RPrM" + "VYV.MPRM" + "VY..RRRM", artwork: "fawn"),

            // 9. Red Panda
            new(8, "VYPMR",
                "YYYYYVVY" + "y....VvV" + ".PPPPPPV" +
                ".PpPPPPV" + ".MRRRMRY" + "MMMrRMMV" +
                "RRmRMRMY" + "..RMRMRV" + "..YVYVYV", artwork: "red-panda"),

            // 10. Shrew
            new(9, "YVRMP",
                "R...VYVV" + "MP..YPpY" + "RP..YPPV" +
                "MPPPPPPV" + "RMRMMMRY" + "mRMMMRRV" +
                "MMRrMyYV" + "...RRYYV" + ".VYVVYYv",
                obstacles: new[] { BoardObstacle.FrozenAt(68, 2) }),

            // 11. Hedgehog
            new(10, "YTPMRV",
                "YTTYTTYY" + "YMMmPPTT" + "TMpMPMPP" +
                "Y.PPM..M" + "Y.RVV.RP" + "y.VVR.rM" +
                "YYRRVRVP" + "YtVVvR.M" + "TTRVRV..",
                obstacles: new[] { BoardObstacle.KeyAtExit(40, 'T') }),

            // 12. Robin
            new(11, "TYVRMP",
                "RRrVVRVV" + "VRv..pPR" + ".VV.PMPV" +
                ".YT.PMPR" + ".YTYPmPV" + "TTYTMPMV" +
                "YTtYMMMR" + "YYyTM..R" + "YTTYPM.R"),

            // 13. Ladybug
            new(12, "PMRVYT",
                "PPMPMMPM" + "P....VRP" + "MpmTVRVM" +
                "...YRVRP" + "yYYTVvRM" + "YTTYVVVM" +
                "TYYTRR.P" + "TYTtrR.P" + "YTYTVR.M"),

            // 14. Hummingbird
            new(13, "TYVLRMP",
                "VL.RM.PP" + "VV.Mr.pP" + "LLRR..PP" +
                "VVRM.yYP" + "LLMMYtTP" + "VVRMTYTP" +
                "LvRmYTY." + "lVMRTYT." + "LLRMYTYT", artwork: "hummingbird"),

            // 15. Lovebird
            new(14, "PMRLVYT",
                "VY.LRPM." + "YY.RLP.." + "YyTlLMMP" +
                "VVTRR.Pm" + "VvTLR.pM" + "YYT.LrMP" +
                "VVT.RLPM" + "VYTTLRMP" + "YVTtRLPM", artwork: "lovebird",
                obstacles: new[] { BoardObstacle.HiddenAt(40), BoardObstacle.FrozenAt(26, 2) }),

            // 16. Guinea Pig
            new(15, "MPTYVLR",
                "VYTTTT.." + "YVtTTTTM" + "yvYVVY.P" +
                "VYVVY..P" + "YYV..LRM" + "LRlLRLLM" +
                "RLRRLRRP" + "PPp..LrM" + "PMmMPMPM", artwork: "guinea-pig"),

            // 17. Chick
            new(16, "PMRGLVYT",
                "VLVLV..P" + "VyTGRpMM" + "LYT.RMPM" +
                "VYY.RG.m" + "L.Ytrg.P" + "V.TTGGRP" +
                "VvYTRGPM" + "LlTYGRMP" + "LLYTGRPM", artwork: "chick"),

            // 18. Gosling
            new(17, "MPTYVLGR",
                "..GRRGRG" + "PMMPGrgR" + "MPmpRRGG" +
                "PMPLVLVR" + "MPMVLVlG" + "PMLVvLL." +
                "LVVYTY.." + ".TYtTy.T" + ".YTYTYYT", artwork: "gosling"),

            // 19. Butterfly
            new(18, "RGLVYTPM",
                "TTYTYTY." + "TpPPMMm." + "YMPMPPgr" +
                "TTYyYMGR" + "tYMPMPGR" + "L....RGG" +
                "VlLLVLVR" + "LVvVVLLR" + "V..GRGRG"),

            // 20. Dragonfly
            new(19, "MPTYVLKGR",
                "TYTYTMPP" + "YTYTYM.M" + "VLVYTPRG" +
                "L.l.TPRR" + "L.V.tMRG" + "Vv.KyPrG" +
                "LVKK.MgR" + "VLKKpmRG" + "LVKkPMGG"),

            // 21. Goat Kid
            new(20, "RGKLVYTPM",
                ".MMRGGRG" + "V.MRKp.R" + "Y.MGLTPP" +
                "YYMGlL.T" + "VVmRLKPT" + "YYMGKKtP" +
                "vV.RkLTT" + "Yy.rLKTP" + "VVGgKLPT", artwork: "goat-kid"),

            // 22. Snail
            new(21, "GRMPTYVLK",
                "YTYTTYYT" + "TVYTyYtT" + ".L.VvVLV" +
                "PLlLVLVL" + "MPPMPMmP" + "K..MMPpM" +
                "KKK..RGR" + "KkKGRrGg" + ".RGRGRRG"),

            // 23. Alpaca
            new(22, "RGCKLVYTPM",
                "MPPM.LLl" + "PMPmpRGL" + "MPMMPR.v" +
                "gGRGRG.V" + "RrGR.CcV" + "KCkKCCKV" +
                "CKCK.yYL" + "TYTYTTTV" + "YTYt.LVL", artwork: "alpaca",
                obstacles: new[] { BoardObstacle.KeyAtExit(38, 'M'), BoardObstacle.FrozenAt(46, 2), BoardObstacle.HiddenAt(20) }),

            // 24. Hippo Calf
            new(23, "GRMPTYVLKC",
                "VV..LVLV" + ".vLVlLVL" + "MPMPMpPP" +
                "YT.PmMMM" + "TYTyYYtT" + "Rr.CCKKY" +
                "RGcKKCkT" + "RgKCCKCY" + "GRGRGGR.", artwork: "hippo-calf"),

            // 25. Raccoon
            new(24, "CKLVYTPMRG",
                "PmMVVL.Y" + "M.MLlVyt" + "KCPLvLTT" +
                "CKpV.RgY" + "KKPL.rRY" + "CCMVRGRT" +
                "KCMVGRGY" + "CkP.GG.T" + "cKMPRGYT", artwork: "raccoon"),

            // 26. Panda Cub
            new(25, "GRMPTYVNLKC",
                "NLLNn.Gg" + "LGGRGRrR" + "LRyYYYVY" +
                "lGVVVvYV" + "NRG.TTtT" + "N.CkKKTT" +
                "LN.MpCKC" + "PMPmMCcK" + "MPMPP.KC", artwork: "panda-cub"),

            // 27. Otter
            new(26, "CKLNVYTPMRG",
                "TPT.MRrM" + "PMRMmRMR" + "TR.GgGGG" +
                "PCKKCKCG" + "PCYvVYyY" + "TK.NLLNV" +
                "tcKnNl.V" + "TCkLLNVY" + "pPT.NLYV", artwork: "otter"),

            // 28. Hamster
            new(27, "KCGRMPTYVNL",
                "CK.NLlLN" + "KLNLNNnL" + "C.TTTTtT" +
                "KCPPPpMP" + "KKMmMMPM" + "CC..GRGR" +
                "ckYYvgrG" + "VYVYVGRR" + "YVyV.GGR", artwork: "hamster"),

            // 29. Elephant Calf
            new(28, "CKLNBVYTPMRG",
                "L.YTYCC." + "NLNLTKck" + "LnLNtCKC" +
                "lRNNTVvK" + "GrTyYVBK" + "RGYPMBBC" +
                "gRTMpMB." + "GR.mPPVb" + "RGMPMPBV", artwork: "elephant-calf"),

            // 30. Chinchilla
            new(29, "KCGRMPTYVBNL",
                "L.VBVYTT" + "NvbVBYTY" + "LBVBVByT" +
                "NNLNLl.Y" + "LnPMPPpt" + "kcMPMMmT" +
                "KCPGRGR." + "CKCR.GRg" + "KCKCKGrG", artwork: "chinchilla"),

            // 31. Swallow
            new(30, "LNBVYTPMRGCK",
                "TYYTMPM." + "YC.yPmPR" + "TKBYTtpG" +
                "YCVPPMMG" + "TKBM.LNg" + "kKV.LNnR" +
                "CCVvNlLG" + "KcbBLNrR" + "CKVBNLRG"),

            // 32. Magpie
            new(31, "CGRWMPTYVBNLK",
                "VvVBV.WR" + "bBTKKWRW" + "VBYKkrwR" +
                "BYTKWRRW" + "VTCGc.gG" + "MYGCGCGC" +
                "PyYNLNlL" + "MtTpPnNL" + "PMPMm.LN"),

            // 33. Wren
            new(32, "KLNBVYTPMWRGC",
                ".CgGCGCG" + "TTPPtTPc" + "TPNbBLGC" +
                "PpBnNlWR" + ".NNBBKkW" + "LKLKLKLR" +
                ".MMmMMVr" + "yYYVYVYR" + "VvRRWWWw"),

            // 34. Mole
            new(33, "LKCGRWMPTYVBN",
                ".RWGGCGM" + "TwRGCgCM" + "TRWYcKBM" +
                "PrWvCLnM" + "PWRV.KNm" + "TP.VLLBM" +
                "PTYYKKbN" + "TpVyklBN" + "tPYVLLNB"),

            // 35. Field Mouse
            new(34, "NBVYTPMWRGCKL",
                "GRGRGBBN" + ".KKCRNBN" + "CkCKrBnB" +
                "cCKLRNGb" + "TPTLgRG." + "PLlLVyVV" +
                "TtmWYYvY" + "TPMwMMWV" + "PpW.MWVY",
                obstacles: new[] { BoardObstacle.KeyAtExit(65, 'W'), BoardObstacle.HiddenAt(56), BoardObstacle.FrozenAt(58, 2) }),

            // 36. Penguin Chick
            new(35, "BNLKCGRWMPTYV",
                "GgrRRVY." + "GBNPTy.C" + "RmBTPYKC" +
                "GMNpPVLC" + "RwBTtVKc" + "GWNTPYLC" +
                "WMN.TVKL" + "MWbBYvkl" + "WMNnVYKL", artwork: "penguin-chick"),

            // 37. Seal Pup
            new(36, "VYTPMWRGCKLNB",
                "MmWMNBNN" + "WwMBNnBB" + "WMWbPTPT" +
                "C.PTTpPt" + "cCCCCVYy" + ".YVYVYvV" +
                "rRGgGRGR" + "KkKLlKKR" + "LLLKL.RG", artwork: "seal-pup"),

            // 38. Calf
            new(37, "YVBNLKCGRWMPT",
                "YVYVYVLL" + "MPMMVvKK" + "PMpmyYLK" +
                "MPPnNKlk" + "tT.NBLKL" + "TGCbNRW." +
                "TCGNBRWw" + "TGc.NrWR" + "GCgCBBRW", artwork: "calf"),

            // 39. Duckling
            new(38, "TPMWRGCKLNBVY",
                "gGGRGRGR" + "rP.bBBB." + "RTpBPkKC" +
                "VTtPTCCK" + "YTPTKcKC" + "vMWlLNLK" +
                "VMWMMWNN" + "YmwYYMnL" + "VYVy.WLN", artwork: "duckling"),

            // 40. Capybara
            new(39, "PTYVBNLKCGRWM",
                "TPCCGCGG" + "PTp.cGCg" + "TPTPPNBN" +
                "MmM.tBnB" + "MMKLKNbB" + "lKLkLrNB" +
                "KLK.vRWW" + "YVyVYRwW" + "VYVYRWRR", artwork: "capybara"),

            // 41. Strawberry
            new(40, "RPYVM",
                "YVVYYYYY" + "VvV....y" + "VPPPPPP." +
                "VPPPPpP." + "YRMRRRM." + "VMMRrMMM" +
                "YMRMRmRR" + "VRMRMR.." + "VYVYVY..", artwork: "strawberry"),

            // 42. Watering Can
            new(41, "TYMVPR",
                "MPMMPMPP" + "PRV....P" + "MVRVTmpM" +
                "PRVRY..." + "MRvVTYYy" + "MVVVYTTY" +
                "P.RRTYYT" + "P.RrtTYT" + "M.RVTYTY", artwork: "watering-can"),

            // 43. Toy Truck
            new(42, "VYRMLTP",
                ".MPRL.YV" + "..PLR.YY" + "PMMLlTyY" +
                "mP.RRTVV" + "Mp.RLTvV" + "PMrL.TYY" +
                "MPLR.TVV" + "PMRLTTYV" + "MPLRtTVY", artwork: "toy-truck"),
        };

        // Specimen IDs stay fixed for saved games. This list controls the order players see.
        // Keep the tutorial yard first. Sort color groups by moves, blocked choices, and occupied bays.
        private static readonly int[] CampaignOrder =
        {
            0, 1, 3, 2, 5,
            4, 6, 7, 9, 8,
            12, 10, 11, 13, 15,
            14, 18, 16, 17, 20,
            19, 21, 24, 22, 23,
            26, 27, 25, 30, 29,
            28, 34, 36, 32, 37,
            33, 39, 38, 35, 31
        };

        // Used only to preserve open levels when loading a save made before difficulty sorting.
        private static readonly int[] PreviousCampaignOrder =
        {
            0, 1, 40, 5, 42,
            6, 41, 7, 8, 15,
            16, 26, 27, 38, 2,
            3, 4, 9, 10, 11,
            12, 13, 14, 17, 18,
            19, 20, 21, 22, 23,
            24, 25, 28, 29, 30,
            31, 32, 33, 34, 35,
            36, 37, 39
        };

        private static readonly Definition[] Campaign = BuildCampaign();

        private static Definition[] BuildCampaign()
        {
            var campaign = new Definition[CampaignOrder.Length];
            for (int level = 0; level < campaign.Length; level++)
                campaign[level] = Specimens[CampaignOrder[level]];

            SetTheme(1, FigureTheme.UnitedStates);
            SetTheme(5, FigureTheme.Cottage);
            SetTheme(8, FigureTheme.Germany, boardSpecimen: 1);
            SetTheme(10, FigureTheme.Strawberry);
            SetTheme(13, FigureTheme.Lighthouse);
            SetTheme(15, FigureTheme.Ireland, boardSpecimen: 2);
            SetTheme(18, FigureTheme.Pizza);
            SetTheme(21, FigureTheme.Rocket);
            SetTheme(24, FigureTheme.Cupcake);
            SetTheme(27, FigureTheme.Gift);
            SetTheme(30, FigureTheme.Camera);
            SetTheme(34, FigureTheme.Sailboat);
            SetTheme(38, FigureTheme.MushroomHouse);
            return campaign;

            void SetTheme(int level, FigureTheme theme, int boardSpecimen = -1)
            {
                int index = level - 1;
                Definition original = campaign[index];
                Definition board = boardSpecimen < 0 ? original : Specimens[boardSpecimen];
                campaign[index] = new Definition(original.Specimen, board, theme);
            }
        }

        internal static int Count => CampaignOrder.Length;
        internal static ulong ArchivedSpecimenMask => ((1UL << Specimens.Length) - 1) & ~((1UL << FirstArchivedSpecimen) - 1);
        internal static Definition Get(int level) => Campaign[level];
        internal static Definition OriginalBoard(int level) => Specimens[CampaignOrder[level]];
        internal static int LevelForSpecimen(int specimen) => System.Array.IndexOf(CampaignOrder, specimen);
        internal static bool TryGetArchivedSpecimen(int specimen, out Definition definition)
        {
            if (specimen >= FirstArchivedSpecimen && specimen < Specimens.Length)
            {
                definition = Specimens[specimen];
                return true;
            }
            definition = default;
            return false;
        }

        internal static ulong PreviouslyOpenSpecimens(ulong completed)
        {
            ulong open = 0;
            for (int level = 1; level < PreviousCampaignOrder.Length; level++)
                if ((completed & (1UL << PreviousCampaignOrder[level - 1])) != 0)
                    open |= 1UL << PreviousCampaignOrder[level];
            return open & ~completed;
        }

        internal static ulong ToSpecimenMask(ulong levels)
        {
            ulong specimens = 0;
            for (int level = 0; level < Count; level++)
                if ((levels & (1UL << level)) != 0) specimens |= 1UL << CampaignOrder[level];
            return specimens;
        }

        internal static ulong ToCampaignMask(ulong specimens)
        {
            ulong levels = 0;
            for (int level = 0; level < Count; level++)
                if ((specimens & (1UL << CampaignOrder[level])) != 0) levels |= 1UL << level;
            return levels;
        }

        internal static string FigureName(int level) => Get(level).Theme switch
        {
            FigureTheme.UnitedStates => "U.S. Flag",
            FigureTheme.Germany => "German Flag",
            FigureTheme.Ireland => "Irish Flag",
            FigureTheme.Cottage => "Garden Cottage",
            FigureTheme.Strawberry => "Strawberry",
            FigureTheme.Lighthouse => "Lighthouse",
            FigureTheme.Pizza => "Pizza Slice",
            FigureTheme.Rocket => "Toy Rocket",
            FigureTheme.Cupcake => "Cupcake",
            FigureTheme.Gift => "Gift Box",
            FigureTheme.Camera => "Camera",
            FigureTheme.Sailboat => "Sailboat",
            FigureTheme.MushroomHouse => "Mushroom House",
            _ => FigureNames[Get(level).Specimen]
        };

        internal static Habitat GardenHabitat(int level) => Get(level).Specimen switch
        {
            0 or 4 or 42 => Habitat.Stone,
            3 or 6 or 8 or 11 or 13 or 14 or 18 or 24 or 30 or 31 or 32 => Habitat.Canopy,
            17 or 19 or 21 or 23 or 26 or 35 or 36 or 38 or 39 or 41 => Habitat.Water,
            9 or 10 or 27 or 29 or 33 or 34 => Habitat.Burrow,
            _ => Habitat.Meadow
        };

        internal static Outline AnimalOutline(int level) => Get(level).Specimen switch
        {
            0 or 2 or 9 or 34 or 36 or 38 => Outline.Tail,
            1 or 4 or 5 or 6 or 8 or 13 or 14 or 15 or 19 or 20 or 25 or 26 => Outline.Legs,
            3 or 10 or 12 or 16 or 17 or 21 or 23 or 24 or 27 or 28 or 37 => Outline.Shell,
            39 => Outline.Scales,
            _ => Outline.Natural
        };
    }
}
