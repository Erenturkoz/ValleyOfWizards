using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace BuyucuArena.Editor
{
    public static class KayKitPaths
    {
        public const string Root = "Assets/ThirdParty/KayKit";
        public const string AdventurersFolder = Root + "/Adventurers";
        public const string SkeletonsFolder = Root + "/Skeletons";
        public const string DungeonFolder = Root + "/Dungeon";

        public const string HealthBottleModel = DungeonFolder + "/bottle_A_brown.fbx";
        public const string EnergyBottleModel = DungeonFolder + "/bottle_C_green.fbx";

        public const string MageModel = AdventurersFolder + "/Mage.fbx";
        public const string StaffModel = AdventurersFolder + "/staff.fbx";
        public const string MageTexture = AdventurersFolder + "/mage_texture.png";
        public const string RigGeneral = AdventurersFolder + "/Rig_Medium_General.fbx";
        public const string RigMovement = AdventurersFolder + "/Rig_Medium_MovementBasic.fbx";

        public static readonly string[] SkeletonModels =
        {
            SkeletonsFolder + "/Skeleton_Minion.fbx",
            SkeletonsFolder + "/Skeleton_Warrior.fbx",
            SkeletonsFolder + "/Skeleton_Rogue.fbx",
            SkeletonsFolder + "/Skeleton_Mage.fbx",
        };

        public const string SkeletonTexture = SkeletonsFolder + "/skeleton_texture.png";
    }

    public static class KayKitImporter
    {
        const string AdventurersSrc = "KayKit_Adventurers_2.0_FREE/KayKit_Adventurers_2.0_FREE";
        const string SkeletonsSrc = "KayKit_Skeletons_1.1_FREE/KayKit_Skeletons_1.1_FREE";
        const string DungeonSrc = "KayKit_Dungeon_Pack_1.1_FREE/KayKit_Dungeon_Pack_1.1_FREE";

        static readonly Regex DungeonPattern = new Regex(
            "^(floor_tile_large.*|floor_tile_small.*|wall|wall_corner|wall_pillar|wall_half|wall_broken|wall_cracked|wall_arched" +
            "|pillar|pillar_decorated|column|box_.*|crates_stacked|barrel_.*|bottle_[abc]_(brown|green)|torch_mounted|torch_lit" +
            "|banner_.*_(red|blue|yellow)|banner_(red|blue|yellow)|chest)\\.fbx$",
            RegexOptions.IgnoreCase);

        static string Downloads => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");

        static string ProjectRoot => Path.GetDirectoryName(Application.dataPath);

        public static void Import()
        {
            string dl = Downloads;
            int copied = 0, skipped = 0;
            var tasks = new List<(string src, string dst)>();

            string adv = Path.Combine(dl, AdventurersSrc);
            tasks.Add((Path.Combine(adv, "Characters/fbx/Mage.fbx"), KayKitPaths.MageModel));
            tasks.Add((Path.Combine(adv, "Assets/fbx(unity)/staff.fbx"), KayKitPaths.StaffModel));
            tasks.Add((Path.Combine(adv, "Assets/fbx(unity)/mage_texture.png"), KayKitPaths.MageTexture));
            tasks.Add((Path.Combine(adv, "Animations/fbx/Rig_Medium/Rig_Medium_General.fbx"), KayKitPaths.RigGeneral));
            tasks.Add((Path.Combine(adv, "Animations/fbx/Rig_Medium/Rig_Medium_MovementBasic.fbx"), KayKitPaths.RigMovement));
            tasks.Add((Path.Combine(adv, "License.txt"), KayKitPaths.AdventurersFolder + "/License.txt"));

            string skel = Path.Combine(dl, SkeletonsSrc);
            foreach (string model in KayKitPaths.SkeletonModels)
                tasks.Add((Path.Combine(skel, "characters/fbx", Path.GetFileName(model)), model));
            tasks.Add((Path.Combine(skel, "assets/fbx(unity)/skeleton_texture.png"), KayKitPaths.SkeletonTexture));
            tasks.Add((Path.Combine(skel, "License.txt"), KayKitPaths.SkeletonsFolder + "/License.txt"));

            string dun = Path.Combine(dl, DungeonSrc);
            string dunAssets = Path.Combine(dun, "Assets/fbx(unity)");
            if (Directory.Exists(dunAssets))
            {
                foreach (string file in Directory.GetFiles(dunAssets, "*.fbx"))
                {
                    string name = Path.GetFileName(file);
                    if (DungeonPattern.IsMatch(name))
                        tasks.Add((file, KayKitPaths.DungeonFolder + "/" + name));
                }
            }
            tasks.Add((Path.Combine(dunAssets, "dungeon_texture.png"), KayKitPaths.DungeonFolder + "/dungeon_texture.png"));
            tasks.Add((Path.Combine(dun, "License.txt"), KayKitPaths.DungeonFolder + "/License.txt"));

            foreach (var (src, dst) in tasks)
            {
                if (!File.Exists(src))
                {
                    Debug.LogError($"[KayKitImporter] Missing source file: {src}");
                    continue;
                }

                string full = Path.Combine(ProjectRoot, dst);
                if (File.Exists(full) && FilesEqual(src, full))
                {
                    skipped++;
                    continue;
                }

                Directory.CreateDirectory(Path.GetDirectoryName(full));
                File.Copy(src, full, true);
                copied++;
                Debug.Log($"[KayKitImporter] Copied {dst}");
            }

            Debug.Log($"[KayKitImporter] Copied {copied}, unchanged {skipped}.");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            KayKitImportSettings.ApplyToAll();
        }

        static bool FilesEqual(string a, string b)
        {
            var fa = new FileInfo(a);
            var fb = new FileInfo(b);
            if (fa.Length != fb.Length) return false;
            return File.ReadAllBytes(a).AsSpan().SequenceEqual(File.ReadAllBytes(b));
        }
    }
}
