using static SaucerAnts.AntPassagePuzzle;

namespace SaucerAnts
{
    internal static class AntPassageLevels
    {
        internal enum Habitat { Stone, Canopy, Water, Meadow, Burrow }
        internal enum Outline { Natural, Tail, Legs, Shell, Scales }
        internal readonly struct Definition
        {
            internal readonly int Specimen;
            internal readonly string LayerOrder, Yard;
            internal readonly int[] ExitCells, ColorCapacity, ColorOffsets;
            internal readonly int TotalGrains;
            internal readonly ulong FullFigure;

            internal Definition(int specimen, string layerOrder, string layout)
            {
                Specimen = specimen;
                LayerOrder = layerOrder;
                ExitCells = new int[layerOrder.Length];
                ColorCapacity = new int[ExitCells.Length];
                ColorOffsets = new int[ExitCells.Length];

                char[] yard = layout.ToCharArray();
                for (int cell = 0; cell < yard.Length; cell++)
                {
                    char symbol = yard[cell];
                    if (symbol == Empty) continue;
                    int color = AntColors.IndexOf(char.ToUpperInvariant(symbol));
                    if (char.IsLower(symbol))
                    {
                        ExitCells[color] = cell;
                        yard[cell] = Empty;
                    }
                    else ColorCapacity[color]++;
                }
                Yard = new string(yard);

                int total = 0;
                for (int color = 0; color < ColorCapacity.Length; color++)
                {
                    ColorOffsets[color] = total;
                    total += ColorCapacity[color];
                }
                TotalGrains = total;
                FullFigure = (1UL << total) - 1;
            }
        }

        private static readonly string[] AnimalNames =
        {
            "Lizard", "Spider", "Frog", "Beetle", "Mantis", "Scorpion",
            "Centipede", "Antlion", "Wasp", "Shrew", "Hedgehog", "Robin",
            "Ladybug", "Grasshopper", "Cricket", "Earwig", "Cockroach", "Cicada",
            "Butterfly", "Dragonfly", "Millipede", "Snail", "Slug", "Woodlouse",
            "Caterpillar", "Silverfish", "Harvestman", "Tick", "Termite", "Glowworm",
            "Swallow", "Magpie", "Wren", "Mole", "Field Mouse", "Bat",
            "Salamander", "Tortoise", "Garter Snake", "Pangolin"
        };

        // Read each yard from top to bottom. Lowercase symbols mark exits and uppercase symbols mark ants.
        // LayerOrder lists the picture colors from outside to inside.
        private static readonly Definition[] Levels =
        {
            // 1. Lizard
            new(0, "PMY",
                "..MMPP.." + ".PPMMYYY" + ".pPPYYYY" +
                "MPMMYY.Y" + "PMPMMmYP" + "MPPPYMYP" +
                ".PPPYYPP" + "MPPPYyPP" + "MMPP.YYP"),

            // 2. Spider
            new(1, "PMY",
                "PYPY.YYP" + "PPPPPYYY" + "PpPPPPYP" +
                "MMPMM..P" + "MPPYMm.." + "MMMYYMMM" +
                "MMPYP..M" + ".YY.PyPP" + "YYYYPPPP"),

            // 3. Frog
            new(2, "PMY",
                "YPYY..YY" + "YPYYMMYY" + "MpYYYMPP" +
                "MMM.MMPP" + "PPM.PmPP" + "PP...PPY" +
                "PPPMPMMY" + "PPPMPyYY" + "..MPPPPY"),

            // 4. Beetle
            new(3, "YPM",
                "Y.YPPPPY" + "PYPYYYY." + "Pp.MPPMY" +
                "MMP.P.M." + ".YPMYmYM" + "MPPPY.YP" +
                "PPYYPYMP" + "YPMPPyP." + "PPMMMMMP"),

            // 5. Mantis
            new(4, "PMRY",
                "PMPMM..." + "MPpPm..." + "MMPMPPRR" +
                "PPYYyYYY" + "MMRYRRRr" + "PPMMYYRR" +
                "..MPYRYY" + "..MPRRYY" + "..MPRYRR"),

            // 6. Scorpion
            new(5, "MPYR",
                "PPMMMMmP" + "MMPPMMMP" + "PRYpPPPM" +
                "MRYMPRRR" + "PRYMPR.R" + "M.RRRY.Y" +
                "P.YYYR.r" + "..yYRY.Y" + "..YYYR.."),

            // 7. Centipede
            new(6, "RYPM",
                "...YRRYR" + ".y.YRYRY" + ".RYRYR.." +
                "RrRYRRY." + "RYYYRYY." + "MPMMPPM." +
                "MMPPmMP." + "MPMMPMpP" + "PMPPMPMP"),

            // 8. Antlion
            new(7, "RMPYV",
                "Y...RMRR" + "YY...PpR" + "yY.mPPPM" +
                "VVVMMPPR" + "YVVYMPPR" + "VYvVMPPM" +
                "YVY.RPrM" + "VYV.MPRM" + "VY..RRRM"),

            // 9. Wasp
            new(8, "VYPMR",
                "YYYYYVVY" + "y....VvV" + ".PPPPPPV" +
                ".PpPPPPV" + ".MRRRMRY" + "MMMrRMMV" +
                "RRmRMRMY" + "..RMRMRV" + "..YVYVYV"),

            // 10. Shrew
            new(9, "YVRMP",
                "R...VYVV" + "MP..YPpY" + "RP..YPPV" +
                "MPPPPPPV" + "RMRMMMRY" + "mRMMMRRV" +
                "MMRrMyYV" + "...RRYYV" + ".VYVVYYv"),

            // 11. Hedgehog
            new(10, "YTPMRV",
                "YTTYTTYY" + "YMMmPPTT" + "TMpMPMPP" +
                "Y.PPM..M" + "Y.RVV.RP" + "y.VVR.rM" +
                "YYRRVRVP" + "YtVVvR.M" + "TTRVRV.."),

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

            // 14. Grasshopper
            new(13, "TYVLRMP",
                "VL.RM.PP" + "VV.Mr.pP" + "LLRR..PP" +
                "VVRM.yYP" + "LLMMYtTP" + "VVRMTYTP" +
                "LvRmYTY." + "lVMRTYT." + "LLRMYTYT"),

            // 15. Cricket
            new(14, "PMRLVYT",
                "VY.LRPM." + "YY.RLP.." + "YyTlLMMP" +
                "VVTRR.Pm" + "VvTLR.pM" + "YYT.LrMP" +
                "VVT.RLPM" + "VYTTLRMP" + "YVTtRLPM"),

            // 16. Earwig
            new(15, "MPTYVLR",
                "VYTTTT.." + "YVtTTTTM" + "yvYVVY.P" +
                "VYVVY..P" + "YYV..LRM" + "LRlLRLLM" +
                "RLRRLRRP" + "PPp..LrM" + "PMmMPMPM"),

            // 17. Cockroach
            new(16, "PMRGLVYT",
                "VLVLV..P" + "VyTGRpMM" + "LYT.RMPM" +
                "VYY.RG.m" + "L.Ytrg.P" + "V.TTGGRP" +
                "VvYTRGPM" + "LlTYGRMP" + "LLYTGRPM"),

            // 18. Cicada
            new(17, "MPTYVLGR",
                "..GRRGRG" + "PMMPGrgR" + "MPmpRRGG" +
                "PMPLVLVR" + "MPMVLVlG" + "PMLVvLL." +
                "LVVYTY.." + ".TYtTy.T" + ".YTYTYYT"),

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

            // 21. Millipede
            new(20, "RGKLVYTPM",
                ".MMRGGRG" + "V.MRKp.R" + "Y.MGLTPP" +
                "YYMGlL.T" + "VVmRLKPT" + "YYMGKKtP" +
                "vV.RkLTT" + "Yy.rLKTP" + "VVGgKLPT"),

            // 22. Snail
            new(21, "GRMPTYVLK",
                "YTYTTYYT" + "TVYTyYtT" + ".L.VvVLV" +
                "PLlLVLVL" + "MPPMPMmP" + "K..MMPpM" +
                "KKK..RGR" + "KkKGRrGg" + ".RGRGRRG"),

            // 23. Slug
            new(22, "RGCKLVYTPM",
                "MPPM.LLl" + "PMPmpRGL" + "MPMMPR.v" +
                "gGRGRG.V" + "RrGR.CcV" + "KCkKCCKV" +
                "CKCK.yYL" + "TYTYTTTV" + "YTYt.LVL"),

            // 24. Woodlouse
            new(23, "GRMPTYVLKC",
                "VV..LVLV" + ".vLVlLVL" + "MPMPMpPP" +
                "YT.PmMMM" + "TYTyYYtT" + "Rr.CCKKY" +
                "RGcKKCkT" + "RgKCCKCY" + "GRGRGGR."),

            // 25. Caterpillar
            new(24, "CKLVYTPMRG",
                "PmMVVL.Y" + "M.MLlVyt" + "KCPLvLTT" +
                "CKpV.RgY" + "KKPL.rRY" + "CCMVRGRT" +
                "KCMVGRGY" + "CkP.GG.T" + "cKMPRGYT"),

            // 26. Silverfish
            new(25, "GRMPTYVNLKC",
                "NLLNn.Gg" + "LGGRGRrR" + "LRyYYYVY" +
                "lGVVVvYV" + "NRG.TTtT" + "N.CkKKTT" +
                "LN.MpCKC" + "PMPmMCcK" + "MPMPP.KC"),

            // 27. Harvestman
            new(26, "CKLNVYTPMRG",
                "TPT.MRrM" + "PMRMmRMR" + "TR.GgGGG" +
                "PCKKCKCG" + "PCYvVYyY" + "TK.NLLNV" +
                "tcKnNl.V" + "TCkLLNVY" + "pPT.NLYV"),

            // 28. Tick
            new(27, "KCGRMPTYVNL",
                "CK.NLlLN" + "KLNLNNnL" + "C.TTTTtT" +
                "KCPPPpMP" + "KKMmMMPM" + "CC..GRGR" +
                "ckYYvgrG" + "VYVYVGRR" + "YVyV.GGR"),

            // 29. Termite
            new(28, "CKLNBVYTPMRG",
                "L.YTYCC." + "NLNLTKck" + "LnLNtCKC" +
                "lRNNTVvK" + "GrTyYVBK" + "RGYPMBBC" +
                "gRTMpMB." + "GR.mPPVb" + "RGMPMPBV"),

            // 30. Glowworm
            new(29, "KCGRMPTYVBNL",
                "L.VBVYTT" + "NvbVBYTY" + "LBVBVByT" +
                "NNLNLl.Y" + "LnPMPPpt" + "kcMPMMmT" +
                "KCPGRGR." + "CKCR.GRg" + "KCKCKGrG"),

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
                "TtmWYYvY" + "TPMwMMWV" + "PpW.MWVY"),

            // 36. Bat
            new(35, "BNLKCGRWMPTYV",
                "GgrRRVY." + "GBNPTy.C" + "RmBTPYKC" +
                "GMNpPVLC" + "RwBTtVKc" + "GWNTPYLC" +
                "WMN.TVKL" + "MWbBYvkl" + "WMNnVYKL"),

            // 37. Salamander
            new(36, "VYTPMWRGCKLNB",
                "MmWMNBNN" + "WwMBNnBB" + "WMWbPTPT" +
                "C.PTTpPt" + "cCCCCVYy" + ".YVYVYvV" +
                "rRGgGRGR" + "KkKLlKKR" + "LLLKL.RG"),

            // 38. Tortoise
            new(37, "YVBNLKCGRWMPT",
                "YVYVYVLL" + "MPMMVvKK" + "PMpmyYLK" +
                "MPPnNKlk" + "tT.NBLKL" + "TGCbNRW." +
                "TCGNBRWw" + "TGc.NrWR" + "GCgCBBRW"),

            // 39. Garter Snake
            new(38, "TPMWRGCKLNBVY",
                "gGGRGRGR" + "rP.bBBB." + "RTpBPkKC" +
                "VTtPTCCK" + "YTPTKcKC" + "vMWlLNLK" +
                "VMWMMWNN" + "YmwYYMnL" + "VYVy.WLN"),

            // 40. Pangolin
            new(39, "PTYVBNLKCGRWM",
                "TPCCGCGG" + "PTp.cGCg" + "TPTPPNBN" +
                "MmM.tBnB" + "MMKLKNbB" + "lKLkLrNB" +
                "KLK.vRWW" + "YVyVYRwW" + "VYVYRWRR"),
        };

        internal static int Count => Levels.Length;
        internal static Definition Get(int level) => Levels[level];
        internal static string AnimalName(int level) => AnimalNames[Get(level).Specimen];

        internal static Habitat GardenHabitat(int level) => Get(level).Specimen switch
        {
            0 or 5 or 6 or 17 or 23 or 25 or 38 or 39 => Habitat.Stone,
            1 or 8 or 11 or 15 or 18 or 26 or 29 or 30 or 31 or 32 or 35 => Habitat.Canopy,
            2 or 19 or 21 or 22 or 36 or 37 => Habitat.Water,
            7 or 9 or 10 or 16 or 20 or 27 or 28 or 33 or 34 => Habitat.Burrow,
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
