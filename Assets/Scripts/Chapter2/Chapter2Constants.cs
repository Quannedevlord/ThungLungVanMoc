namespace ThungLungVanMoc.Chapter2
{
    /// <summary>
    /// Shared scene, spawn, checkpoint, crystal, seal gate, and story-flag identifiers
    /// reused across all Chapter 2 ("Rừng Thì Thầm") scenes (Map 2A -> 2B -> 2C -> 2D).
    /// </summary>
    public static class Chapter2Constants
    {
        // Scene names
        public const string SceneMap1D = "Map1D_BossArena";
        public const string SceneMap2A = "Map2A_WhisperingOutskirts";
        public const string SceneMap2B = "Map2B_DeepWhisperingWoods";
        public const string SceneMap2C = "Map2C_RootSanctuaryApproach";
        public const string SceneMap2D = "Map2D_AncientTreeArena";
        public const string SceneMap3A = "Map3A_MirrorLake";

        // Spawn markers
        public const string SpawnFromMap1D = "Spawn_FromMap1D";
        public const string SpawnFromMap2A = "Spawn_FromMap2A";
        public const string SpawnFromMap2B = "Spawn_FromMap2B";
        public const string SpawnFromMap2C = "Spawn_FromMap2C";
        public const string SpawnFromMap2D = "Spawn_FromMap2D";
        public const string SpawnFromMap3A = "Spawn_FromMap3A";
        public const string SpawnCheckpointMap2A = "Spawn_Checkpoint_Map2A";
        public const string SpawnCheckpointMap2B = "Spawn_Checkpoint_Map2B";
        public const string SpawnCheckpointMap2C = "Spawn_Checkpoint_Map2C";
        public const string SpawnCheckpointMap2D = "Spawn_Checkpoint_Map2D";

        // Map 1D return spawn when coming back from Map 2A
        public const string SpawnMap1DFromMap2A = "Spawn_FromMap2A";

        // Boss IDs
        public const string Map1DBossId = "boss_guardian_map1d";
        public const string Map2DBossId = "boss_ancient_tree_map2d";

        // Map 2A Collectibles, Seal Gate & Story Flags
        public const string StoryFlagSwordResonance2A = "ch2_2a_sword_resonance_intro";
        public const string CrystalPrefix2A = "ch2_2a_crystal_";
        public const string Crystal2AWest = "ch2_2a_crystal_west";
        public const string Crystal2AEast = "ch2_2a_crystal_east";
        public const string SealGate2ATo2B = "ch2_2a_seal_to_2b";
        public const int RequiredCrystals2A = 2;

        // Map 2B Deep Whispering Woods Anchors, Seal Gate & Story Flags
        public const string StoryFlagDeepWoodsIntro2B = "ch2_2b_deep_woods_intro";
        public const string StoryFlagMiraClue2B = "ch2_2b_mira_camp_clue";
        public const string AnchorPrefix2B = "ch2_2b_anchor_";
        public const string Anchor2BWest = "ch2_2b_anchor_west";
        public const string Anchor2BEast = "ch2_2b_anchor_east";
        public const string Anchor2BNorth = "ch2_2b_anchor_north";
        public const int RequiredAnchors2B = 3;
        public const string SealGate2BTo2C = "ch2_2b_seal_to_2c";

        // Map 2C Root Sanctuary Approach flags
        public const string StoryFlagRootMonolith2C = "ch2_2c_root_seal_monolith";

        // Map 2B / 2C / 2D Story & Elemental Resonance Flags
        public const string StoryFlagRangerRescued2B = "ch2_2b_ranger_rescued";
        public const string StoryFlagEnteredSanctuary2C = "ch2_2c_entered_sanctuary";
        public const string StoryFlagRootSealRestored2D = "ch2_2d_root_seal_restored";
        public const string StoryFlagWoodResonanceUnlocked = "ch2_2d_wood_resonance";
        public const int WoodResonanceAtkBonus = 8;
        public const int Map2DBossExpReward = 400;
    }
}
