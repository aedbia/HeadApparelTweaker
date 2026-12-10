using ABEasyLib;
using HarmonyLib;
using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using Verse;

namespace HeadApparelTweaker
{
    public class HATweakerMod : Mod
    {
        public static HATweakerSetting setting;
        public static int AlienIndex = -1;
        public HATweakerMod(ModContentPack content) : base(content)
        {
            setting = GetSettings<HATweakerSetting>();
            string end = "";
            try
            {
                AlienIndex = LoadedModManager.RunningModsListForReading.FindIndex(mod => mod.PackageIdPlayerFacing == "erdelf.HumanoidAlienRaces");
                if (AlienIndex == -1)
                {
                    AlienIndex = LoadedModManager.RunningModsListForReading.FindIndex(mod => mod.PackageIdPlayerFacing == "erdelf.HumanoidAlienRaces.dev");
                }
                Harmony harmony = new(Content.PackageIdPlayerFacing);
                HarmonyPatchA5.PatchAllByHAT(harmony);
                end = "[HAT]Patch";
                if (AlienIndex != -1)
                {
                    new HarmonyPatchA5.HarmonyPatchAlienRace(harmony);
                    end = "[HAT]Alien Patch";
                }
            }
            catch
            {
                Log.Error(end + " Failed");
            }
        }
        public override void DoSettingsWindowContents(Rect inRect)
        {
            SettingsWindowContents.DoSettingsWindowContents(inRect);
        }

        public override string SettingsCategory()
        {
            string name = "ABHATweaker".Translate();
            if (name.NullOrEmpty())
            {
                name = "AB's Head Apparel Tweaker";
            }
            return name;
        }

        public override void WriteSettings()
        {
            SettingsWindowContents.WriteSettings();
            base.WriteSettings();
        }

        /*public static void ResolveAllApparelGraphics()
        {
            if (Current.Game == null || Current.Game.CurrentMap == null)
            {
                return;
            }
            Map map = Current.Game.CurrentMap;
            if (map.mapPawns != null && !map.mapPawns.AllPawns.NullOrEmpty())
            {
                foreach (Pawn pawn in map.mapPawns.AllPawns)
                {
                    if (pawn.apparel != null)
                    {
                        pawn.Drawer?.renderer?.SetAllGraphicsDirty();
                    }
                }
            }

        }*/
    }

    [StaticConstructorOnStartup]
    public static class HATweakerCache
    {
        public static List<ThingDef> HeadApparel = [];
        internal static Texture texture = null;
        internal static Texture2D modUI = ContentFinder<Texture2D>.Get("UI/Buttons/body_apparel_ui");
        internal static bool Initialized = false;
        public static HATweakerUtility.AlienCompatible alienCompatible = null;
        public static List<string> Layers
        {
            get
            {
                var headLayerList = DefDatabase<HeadLayerListDef>.AllDefs;
                return [.. headLayerList.Where(a => !a.HeadLayerList.NullOrEmpty()).SelectMany(a => a.HeadLayerList)];
            }
        }
        public static bool IsColonist(Pawn pawn)
        {
            ///cache rewriting now.
            return pawn.IsColonist;
        }
        static HATweakerCache()
        {
            HeadApparel = GetAllOverHead();
            HATweakerSetting.InitSetting();
            if (!HeadApparel.NullOrEmpty())
            {
                HATweakerMod.setting.ExposeData();
                HATweakerSetting.InitSetting();
                HATweakerMod.setting.Write();
            }
            if (HATweakerMod.AlienIndex != -1)
            {
                alienCompatible = new HATweakerUtility.AlienCompatible();
            }
            Initialized = true;
        }

        public static List<ThingDef> GetAllOverHead()
        {
            List<ThingDef> BodyHeadApparel = [.. DefDatabase<ThingDef>.AllDefs.Where(x => x != null && x.IsApparel &&
            (((!x.apparel.bodyPartGroups.NullOrEmpty()) && (x.apparel.bodyPartGroups.Contains(BodyPartGroupDefOf.FullHead) || x.apparel.bodyPartGroups.Contains(BodyPartGroupDefOf.UpperHead) || x.apparel.bodyPartGroups.Contains(BodyPartGroupDefOf.Eyes)))
            || ((!x.apparel.layers.NullOrEmpty()) && x.apparel.layers.Any(a => Layers.Contains(a.defName)))))];
            return BodyHeadApparel;
        }

    }

    public static class HATweakerUtility
    {
        internal static List<ThingStyleDef> GetThingStyleDefs(ThingDef def)
        {
            if (def == null || !def.CanBeStyled())
            {
                return [];
            }
            List<ThingStyleDef> styles = [.. DefDatabase<StyleCategoryDef>.AllDefs
                                .SelectMany(sc => sc.thingDefStyles?
                                    .Where(ts => ts.StyleDef != null && ts.ThingDef == def)
                                    .Select(ts => ts.StyleDef) ?? [])];
            var random = def.randomStyle?.Select(a => a.StyleDef).Where(a => a != null);
            if (random != null && random.Any())
            {
                styles.AddRangeUnique(random);
            }
            return styles;
        }
        internal static void DrawPawnCacheWithApparel(Pawn pawn, Apparel apparel, Vector2 size, Rot4 direction, out Texture texture)
        {
            PawnTextureExtensions.GetPawnCacheWithApparel(pawn, apparel, size, direction, out Texture tex);
            texture = tex;
        }

        internal static bool IsHeadApparel(ThingDef def)
        {
            return def.IsApparel && HATweakerCache.Layers.Contains(def.apparel.LastLayer.defName);
        }
        internal static T IsRotationData<T>(object obj)
        {
            if (obj is T t)
            {
                return t;
            }
            else
            {
                return default;
            }
        }

        internal static GUIStyle GetLabelStyle(TextAnchor anchor)
        {
            return new GUIStyle(Text.CurFontStyle)
            {
                alignment = anchor
            };
        }
        internal static Apparel NewApparel(ThingDef def)
        {
            if (def == null)
            {
                return null;
            }
            ThingDef stuff = null;
            if (def.MadeFromStuff)
            {
                stuff = GenStuff.DefaultStuffFor(def);
            }
            Apparel thing = (Apparel)ThingMaker.MakeThing(def, stuff);
            return thing;
        }

        internal static void Notify_PositionChanged(this Pawn pawn, IntVec3 ago, IntVec3 now)
        {
            if (HATweakerSetting.enableExperimental)
            {
                Task.Run(() =>
                    {
                        try
                        {
                            if (NeedRedrawGraphics(pawn, ago, now))
                            {
                                pawn.Drawer?.renderer?.SetAllGraphicsDirty();
                            }
                        }
                        catch (Exception e)
                        {
                            Log.Error(e.Message);
                        }
                    }
                );
            }
            else
            {
                if (NeedRedrawGraphics(pawn, ago, now))
                {
                    pawn.Drawer?.renderer?.SetAllGraphicsDirty();
                }
            }

        }

        private static bool NeedRedrawGraphics(Pawn pawn, IntVec3 ago, IntVec3 now)
        {
            if (pawn == null || !pawn.Spawned)
            {
                return false;
            }
            Map map = pawn.MapHeld;
            if (map == null)
                return false;
            if (!ago.InBounds(map) || !now.InBounds(map)) return false;
            bool a = ago.UsesOutdoorTemperature(map);
            bool b = now.UsesOutdoorTemperature(map);
            if (a != b)
            {
                return true;
            }
            bool a0 = ago.GetThingList(map).Any(obj => obj is Building_Bed);
            bool b0 = now.GetThingList(map).Any(obj => obj is Building_Bed);
            if (a0 != b0)
            {
                return true;
            }
            else if (a0 && b0 && !pawn.InBed())
            {
                return true;
            }
            if (!ModsConfig.OdysseyActive) return false;

            bool a1 = ago.GetVacuum(map) == 0;
            bool b1 = now.GetVacuum(map) == 0;
            if (a1 != b1)
            {
                return true;
            }
            return false;
        }

        public class AlienCompatible
        {
            public Dictionary<int, string> AllAddons = [];
            public Dictionary<int, List<Texture2D>> textures = [];
            public AlienCompatible()
            {
                List<AlienRace.ThingDef_AlienRace> allRaces = [.. DefDatabase<AlienRace.ThingDef_AlienRace>.AllDefs];
                if (allRaces.NullOrEmpty())
                {
                    return;
                }
                for (int k = 0; k < allRaces.Count; k++)
                {
                    string a = allRaces[k].defName;
                    for (int i = 0; i < allRaces[k].alienRace.generalSettings.alienPartGenerator.bodyAddons.Count; i++)
                    {
                        AlienRace.AlienPartGenerator.BodyAddon addon = allRaces[k].alienRace.generalSettings.alienPartGenerator.bodyAddons[i];
                        string b = a + "|" + (addon.Name.NullOrEmpty() ? "null" : addon.Name) + "|" + (addon.path.NullOrEmpty() ? "null" : addon.path);
                        int hash = addon.GetHashCode();
                        AllAddons.SetOrAdd(hash, b);
                        if (!addon.path.NullOrEmpty())
                        {
                            try
                            {
                                SetAddonTextureAndHash(addon.path, hash);
                            }
                            catch
                            {
                                continue;
                            }
                        }
                    }
                }
                List<AlienRace.RaceSettings> allUnA = [.. DefDatabase<AlienRace.RaceSettings>.AllDefs];
                for (int k = 0; k < allUnA.Count; k++)
                {
                    string a = allUnA[k].defName;
                    for (int i = 0; i < allUnA[k].universalBodyAddons.Count; i++)
                    {
                        AlienRace.AlienPartGenerator.BodyAddon addon = allUnA[k].universalBodyAddons[i];
                        string b = a + "|" + (addon.Name.NullOrEmpty() ? "null" : addon.Name) + "|" + (addon.path.NullOrEmpty() ? "null" : addon.path);
                        int hash = addon.GetHashCode();
                        AllAddons.SetOrAdd(hash, b);
                        if (!addon.path.NullOrEmpty())
                        {
                            try
                            {
                                SetAddonTextureAndHash(addon.path, hash);
                            }
                            catch
                            {
                                continue;
                            }
                        }
                    }
                }
            }
            public void SetAddonTextureAndHash(string path, int hash)
            {
                var texS = ContentFinder<Texture2D>.Get(path + "_south", false);
                var texN = ContentFinder<Texture2D>.Get(path + "_north", false);
                var texE = ContentFinder<Texture2D>.Get(path + "_east", false);
                var texW = ContentFinder<Texture2D>.Get(path + "_west", false);
                List<Texture2D> tex = new List<Texture2D>();
                if (texS != null)
                {
                    tex.Add(texS);
                }
                if (texN != null)
                {
                    tex.Add(texN);
                }
                if (texE != null)
                {
                    tex.Add(texE);
                }
                if (texW != null)
                {
                    tex.Add(texW);
                }
                if (textures == null)
                {
                    textures = new Dictionary<int, List<Texture2D>>();
                }
                if (!tex.NullOrEmpty())
                {
                    textures.SetOrAdd(hash, tex);
                }
                /*if (graphics != null && graphics.Count() != 0)
                {
                    var gra = graphics.First();
                    string path = gra.GetPath();
                    if (!path.NullOrEmpty())
                    {
                        Log.Warning(path);
                        var tex = ContentFinder<Texture2D>.Get(path,false);

                    }
                }*/
            }
        }
    }

    public class HeadLayerListDef : Def
    {
        public List<string> HeadLayerList = [];
    }
}