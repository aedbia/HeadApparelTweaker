using ABEasyLib;
using ABEasyLib.ABExtensions;
using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace HeadApparelTweaker
{
    public static class SettingsWindowContents
    {
        internal static ThingDef choose;
        private static Vector2 loc = Vector2.zero;
        private static Rot4 direction = Rot4.South;
        internal static Pawn pawn = null;
        internal static Apparel apparel = null;
        private static Vector2 position0 = Vector2.zero;
        private static float height0 = 0;
        private static bool copy = false;
        private static bool ReDrawPawnTexture = true;
        private static Color color = new ColorInt(38, 43, 43).ToColor;
        private static bool reFliter = true;
        private static readonly QuickSearchWidget quickSearch = new();
        private static int TabInt = 0;
        private static ThingStyleDef chooseStyle;
        internal static bool ShowPawnGraphic = false;
        private static List<ThingDef> thingDefCache = [];
        internal static bool showBodyApparel = true;
        private static HATweakerSetting.HATSettingData copyData = null;
        private static ScrollViewWidgets<BasicSettingUnit> basicSettings;
        private static List<TabRecord> tabs = [];
        private static bool drawScrollBar = false;

        private static void SetTabInt(int i)
        {
            TabInt = i;
            Reset();
            if (i > tabs.Count - 1)
            {
                return;
            }
            for (int a = 0; a < tabs.Count; a++)
            {
                if (a == i)
                {
                    tabs[a].selected = true;
                }
                else
                {
                    tabs[a].selected = false;
                }
            }
        }
        public static string SettingValueString(int index)
        {
            return index switch
            {
                0 => (string)"No_Graphic".Translate(),
                1 => (string)"No_Hair".Translate(),
                2 => (string)"No_Beard".Translate(),
                3 => (string)"Hide_Indoor".Translate(),
                4 => (string)"Hide_No_Fight".Translate(),
                5 => (string)"Hide_In_Bed".Translate(),
                6 => (string)"Hide_Non_Vacuum".Translate(),
                _ => throw new IndexOutOfRangeException("Invalid index for SettingValue: " + index),
            };
        }
        public static void DoSettingsWindowContents(Rect inRect)
        {
            if (!HATweakerCache.Initialized)
            {
                return;
            }
            List<ThingDef> list = HATweakerCache.HeadApparel;
            if (list.NullOrEmpty())
            {
                return;
            }

            if (choose == null)
            {
                choose = list.First();
                ReDrawPawnTexture = true;
            }
            float height = inRect.height * 0.04f;
            Rect searchRect = new(inRect.x, inRect.y, inRect.width * 0.3f, height);
            Rect tabsRect = new(inRect.x + inRect.width * 0.31f, inRect.y + height, inRect.width * 0.69f, height);
            quickSearch.OnGUI(searchRect, () => reFliter = true, () => reFliter = true);
            tabs ??= [];
            if (tabs.Empty())
            {
                tabs.Add(new TabRecord("Basic_Settings".Translate(), () =>
                {
                    SetTabInt(0);
                }, TabInt == 0));
                tabs.Add(new TabRecord("Advanced_Settings".Translate(), () =>
                {
                    SetTabInt(1);
                }, TabInt == 1));
                tabs.Add(new TabRecord("Global_Settings".Translate(), () =>
                {
                    SetTabInt(2);
                }, TabInt == 2));
                if (HATweakerMod.AlienIndex != -1)
                {
                    tabs.Add(new TabRecord("Alien_Patch_Settings".Translate(), () =>
                    {
                        SetTabInt(3);
                    }, TabInt == 3));
                }
            }
            TabDrawer.DrawTabs(tabsRect, tabs);
            switch (TabInt)
            {
                case 0:
                    tabs[0].selected = true;
                    DrawBasicSettings(list, inRect);
                    break;
                case 1:
                    tabs[1].selected = true;
                    DrawAdvanceSettings(list, inRect);
                    break;
                case 2:
                    tabs[2].selected = true;
                    DrawGlobalSettings(list, inRect);
                    break;
                case 3 when HATweakerMod.AlienIndex != -1:
                    tabs[3].selected = true;
                    DrawPatchSettings(inRect);
                    break;

            }
        }
        private static void DrawBasicSettings(List<ThingDef> list, Rect inRect)
        {
            if (list.NullOrEmpty())
            {
                return;
            }
            Rect rect0 = inRect.BottomPart(0.95f);
            Widgets.DrawWindowBackground(rect0);

            if (basicSettings == null)
            {
                float innerWidth = rect0.width - 16f;
                basicSettings = new ScrollViewWidgets<BasicSettingUnit>([.. list.Select(def => new BasicSettingUnit(innerWidth, def))], delegate (BasicSettingUnit unit)
                {
                    return quickSearch.filter.Matches(unit.Title);
                });
            }
            if (reFliter)
            {
                basicSettings.NotifyUnitsChange();
            }
            basicSettings.Draw(rect0);
            quickSearch.noResultsMatched = basicSettings.isEmpty;
        }

        private static void DrawAdvanceSettings(List<ThingDef> origin, Rect inRect)
        {
            float LabelHeigh = 30f;
            float itemHeight = LabelHeigh + 5f;
            bool adjustStyles = ModsConfig.IdeologyActive;
            Rect rect0 = inRect.BottomPart(0.95f);
            if (origin.NullOrEmpty())
            {
                return;
            }
            if (reFliter)
            {
                thingDefCache = [.. origin.Where(c => quickSearch.filter.Matches(c.label))];
            }
            Rect outRect = rect0.LeftPart(0.3f);
            Widgets.DrawWindowBackground(outRect);
            GUIStyle labelStyle = HATweakerUtility.GetLabelStyle(TextAnchor.MiddleCenter);

            if (!thingDefCache.NullOrEmpty())
            {
                Rect viewRect = new(-3f, -3f, outRect.width - 26f, itemHeight * thingDefCache.Count + 3f);
                Widgets.BeginScrollView(outRect, ref loc, viewRect, true);

                // 计算可见范围
                // 虚拟列表边界修正
                int startIndex = Mathf.Clamp(Mathf.FloorToInt(loc.y / itemHeight), 0, thingDefCache.Count - 1);
                int visibleCount = Mathf.CeilToInt(outRect.height / itemHeight) + 2;
                int endIndex = Mathf.Clamp(startIndex + visibleCount, 0, thingDefCache.Count);

                for (int idx = startIndex; idx < endIndex; idx++)
                {
                    ThingDef c = thingDefCache[idx];
                    float yPos = idx * itemHeight;
                    Rect rect1 = new(LabelHeigh + 5f, yPos, outRect.width - 60f, LabelHeigh);
                    Rect rect2 = new(0f, yPos, LabelHeigh, LabelHeigh);

                    Widgets.DrawHighlightIfMouseover(rect1);
                    if (Widgets.RadioButtonLabeled(rect1, c.label, choose == c))
                    {
                        choose = c;
                        chooseStyle = null;
                        if (apparel != null && apparel.def == c)
                        {
                            apparel.SetStyleDef(null);
                        }
                        ReDrawPawnTexture = true;
                    }
                    Widgets.DrawBox(rect2);
                    if (c.uiIcon != null)
                        GUI.DrawTexture(rect2, c.uiIcon);
                }
                Widgets.EndScrollView();
                quickSearch.noResultsMatched = false;
            }
            else
            {
                quickSearch.noResultsMatched = true;
            }
            if (choose == null) return;
            ThingDef def = choose;
            HATweakerSetting.SingleInit(def);
            bool isHeadApparel = HATweakerUtility.IsHeadApparel(def);
            HATweakerSetting.HATSettingData data = HATweakerSetting.SettingData[choose.defName];
            Rect main = rect0.RightPart(0.69f);
            Widgets.DrawWindowBackground(main);
            List<ThingStyleDef> styles = null;
            if (ModsConfig.IdeologyActive && adjustStyles && def.CanBeStyled() && !data.ChildrenData.NullOrEmpty())
            {
                styles = HATweakerUtility.GetThingStyleDefs(def);
            }
            Rect outRect0 = main.LeftHalf();
            float uw = outRect0.width - (drawScrollBar ? 17f : 0f);
            Widgets.BeginScrollView(outRect0, ref position0, new(0, 0, uw, height0));
            Rect main1 = new(5f, 5f, uw - 10f, LabelHeigh);
            if (!styles.NullOrEmpty())
            {
                Widgets.DrawBoxSolid(main1, color);
                GUI.Label(main1, "Style".Translate(), labelStyle);
                main1.y += LabelHeigh;
                bool useD = data.UseDefault;
                Widgets.CheckboxLabeled(main1, "Use_Default0".Translate(), ref data.UseDefault);
                if (useD != data.UseDefault)
                {
                    ReDrawPawnTexture = true;
                }
                main1.y += LabelHeigh + 10f;
                Widgets.DrawLineHorizontal(main1.x, main1.y - 5f, main1.width);

                Widgets.DrawHighlightIfMouseover(main1);
                if (chooseStyle == null)
                {
                    Widgets.DrawHighlightSelected(main1);
                }
                labelStyle.alignment = TextAnchor.MiddleRight;
                Rect iconL = new(main1.x, main1.y, main1.height, main1.height);
                Rect labelR = new(main1.x + main1.height, main1.y, main1.width - main1.height, main1.height);
                GUI.DrawTexture(iconL, def.uiIcon);
                GUI.Label(labelR, "Default".Translate(), labelStyle);
                if (Widgets.ButtonInvisible(main1))
                {
                    chooseStyle = null;
                    apparel.SetStyleDef(null);
                    ReDrawPawnTexture = true;
                }
                main1.y += LabelHeigh;
                iconL.y += LabelHeigh;
                labelR.y += LabelHeigh;

                for (int i = 0; i < styles.Count; i++)
                {
                    ThingStyleDef styleDef = styles[i];
                    Widgets.DrawHighlightIfMouseover(main1);
                    if (chooseStyle == styleDef)
                    {
                        Widgets.DrawHighlightSelected(main1);
                    }
                    GUI.DrawTexture(iconL, styleDef.UIIcon);
                    string a = styleDef.label.NullOrEmpty() ? styleDef.defName : styleDef.label;
                    GUI.Label(labelR, a, labelStyle);
                    if (Widgets.ButtonInvisible(main1))
                    {
                        chooseStyle = styleDef;
                        if (apparel != null && apparel.def == choose)
                        {
                            apparel.SetStyleDef(styleDef);
                        }
                        ReDrawPawnTexture = true;
                    }
                    main1.y += LabelHeigh;
                    iconL.y += LabelHeigh;
                    labelR.y += LabelHeigh;
                }
                if (chooseStyle != null && data.ChildrenData.TryGetValue(chooseStyle.defName, out HATweakerSetting.HATSettingData data1))
                {
                    data = data1;
                }
                labelStyle.alignment = TextAnchor.MiddleCenter;
                main1.y += 10f;
                Widgets.DrawLineHorizontal(main1.x, main1.y - 5f, main1.width);
            }
            Widgets.DrawBoxSolid(main1, color);
            GUI.Label(main1, "Basic_Settings".Translate(), labelStyle);
            main1.y += LabelHeigh;
            if (adjustStyles && chooseStyle != null)
            {
                bool useD = data.UseDefault;
                Widgets.CheckboxLabeled(main1, "Use_Default1".Translate(), ref data.UseDefault);
                if (useD != data.UseDefault)
                {
                    ReDrawPawnTexture = true;
                }
                main1.y += LabelHeigh + 10f;
                Widgets.DrawLineHorizontal(main1.x, main1.y - 5f, main1.width);
            }
            LabelHeigh -= 3f;
            main1.height -= 3f;
            int settingValueCount = ModsConfig.OdysseyActive ? 7 : 6;
            for (int i = 0; i < settingValueCount; i++)
            {
                Widgets.DrawHighlightIfMouseover(main1);
                var settingValue = data.SettingValue(i);
                if (Widgets.RadioButtonLabeled(main1, SettingValueString(i), settingValue))
                {
                    data.SettingValue(i) = !settingValue;
                    ReDrawPawnTexture = true;
                }
                main1.y += LabelHeigh;
                if (i == 0 && settingValue)
                {
                    break;
                }
            }
            main1.y += 10f;
            if (isHeadApparel)
            {
                Widgets.DrawLineHorizontal(main1.x, main1.y - 5f, main1.width);
                LabelHeigh += 3f;
                main1.height += 3f;
                Widgets.DrawBoxSolid(main1, color);
                bool adv = data.AdvanceMode;
                Widgets.CheckboxLabeled(main1, "Advance_Mode".Translate(), ref data.AdvanceMode);
                if (adv != data.AdvanceMode)
                {
                    ReDrawPawnTexture = true;
                }
                if (data.AdvanceMode)
                {
                    drawScrollBar = true;
                    main1.y += (main1.height + 2f);
                    Rect copyLoc = new Rect(main1.x, main1.y, main1.height, main1.height);
                    if (Widgets.ButtonImage(copyLoc, TexButton.Copy))
                    {
                        copyData ??= new HATweakerSetting.HATSettingData();
                        copyData.NorthOffset = data.NorthOffset;
                        copyData.EastOffset = data.EastOffset;
                        copyData.SouthOffset = data.SouthOffset;
                        copyData.WestOffset = data.WestOffset;
                        copyData.NorthRotation = data.NorthRotation;
                        copyData.EastRotation = data.EastRotation;
                        copyData.SouthRotation = data.SouthRotation;
                        copyData.WestRotation = data.WestRotation;
                        copyData.size = data.size;
                        copyData.LayerOffset = data.LayerOffset;
                        copy = true;
                    }
                    ;
                    copyLoc.x += copyLoc.width + 5f;
                    if (copy && Widgets.ButtonImage(copyLoc, TexButton.Paste))
                    {
                        data.NorthOffset = copyData.NorthOffset;
                        data.EastOffset = copyData.EastOffset;
                        data.SouthOffset = copyData.SouthOffset;
                        data.WestOffset = copyData.WestOffset;
                        data.NorthRotation = copyData.NorthRotation;
                        data.EastRotation = copyData.EastRotation;
                        data.SouthRotation = copyData.SouthRotation;
                        data.WestRotation = copyData.WestRotation;
                        data.size = copyData.size;
                        data.LayerOffset = copyData.LayerOffset;
                        ReDrawPawnTexture = true;
                    }
                    ;
                    Rect rectAdj = new Rect(main1.x, main1.y + main1.height + 3f, main1.width, (main1.height + 10) * 3);
                    if (ABGuiExtensions.DrawAdjust(rectAdj, "Size".Translate() + ":" + data.size.ToString("F2"), ref data.size.x, ref data.size.y, 0.5f, 2, 0.01f, () => data.size = Vector2.one))
                    {
                        ReDrawPawnTexture = true;
                    }
                    rectAdj.y += rectAdj.height + 2f;

                    if (ABGuiExtensions.DrawAdjust(rectAdj, "South".Translate() + ":" + data.SouthOffset.ToString("F2"), ref data.SouthOffset.x, ref data.SouthOffset.y, -1, 1, 0.01f, () => data.SouthOffset = Vector2.zero))
                    {
                        data.SetOffset(Rot4.South);
                        ReDrawPawnTexture = true;
                    }
                    rectAdj.y += rectAdj.height + 2f;
                    if (ABGuiExtensions.DrawAdjust(rectAdj, "North".Translate() + ":" + data.NorthOffset.ToString("F2"), ref data.NorthOffset.x, ref data.NorthOffset.y, -1, 1, 0.01f, () => data.NorthOffset = Vector2.zero))
                    {
                        data.SetOffset(Rot4.North);
                        ReDrawPawnTexture = true;
                    }
                    rectAdj.y += rectAdj.height + 2f;
                    if (ABGuiExtensions.DrawAdjust(rectAdj, "West".Translate() + ":" + data.WestOffset.ToString("F2"), ref data.WestOffset.x, ref data.WestOffset.y, -1, 1, 0.01f, () => data.WestOffset = Vector2.zero))
                    {
                        data.SetOffset(Rot4.West);
                        ReDrawPawnTexture = true;
                    }
                    rectAdj.y += rectAdj.height + 2f;
                    if (ABGuiExtensions.DrawAdjust(rectAdj, "East".Translate() + ":" + data.EastOffset.ToString("F2"), ref data.EastOffset.x, ref data.EastOffset.y, -1, 1, 0.01f, () => data.EastOffset = Vector2.zero))
                    {
                        data.SetOffset(Rot4.East);
                        ReDrawPawnTexture = true;
                    }
                    rectAdj.y += rectAdj.height + 2f;
                    if (ABGuiExtensions.DrawAdjust(rectAdj, "Rotate".Translate() + ":" + "South".Translate() + "[" + data.SouthRotation.ToString("0") + "]" + "North".Translate() + "[" + data.NorthRotation.ToString("0") + "]", ref data.SouthRotation, ref data.NorthRotation, -180, 180, 1, () =>
                    {
                        data.SouthRotation = 0f;
                        data.NorthRotation = 0f;
                        ReDrawPawnTexture = true;
                    }))
                    {
                        data.SetRotation(Rot4.South);
                        data.SetRotation(Rot4.North);
                        ReDrawPawnTexture = true;
                    }
                    rectAdj.y += rectAdj.height + 2f;
                    if (ABGuiExtensions.DrawAdjust(rectAdj, "Rotate".Translate() + ":" + "East".Translate() + "[" + data.EastRotation.ToString("0") + "]" + "West".Translate() + "[" + data.WestRotation.ToString("0") + "]", ref data.EastRotation, ref data.WestRotation, -180, 180, 1, () =>
                    {
                        data.EastRotation = 0f;
                        data.WestRotation = 0f;
                    }))
                    {
                        data.SetRotation(Rot4.East);
                        data.SetRotation(Rot4.West);
                        ReDrawPawnTexture = true;
                    }
                    main1.height = rectAdj.height * 0.4f;
                    main1.y = rectAdj.y + rectAdj.height + 2f;
                    Widgets.Label(main1.LeftPart(0.7f), "layerOffset".Translate() + ":" + data.LayerOffset.ToString("f4"));
                    bool work = false;
                    if (Widgets.ButtonText(main1.RightPart(0.3f).TopHalf(), "reset".Translate()))
                    {
                        data.LayerOffset = 0f;
                        work = true;
                    }
                    main1.height = rectAdj.height * 0.3f;
                    main1.y += (main1.height + 2f);
                    if (ABGuiExtensions.HorizontalSlider(main1, ref data.LayerOffset, -0.03f, 0.03f, 0.0001f))
                    {
                        work = true;
                    }
                    if (work)
                    {
                        data.GetDrawData(true);
                        ReDrawPawnTexture = true;
                    }
                }
                else
                {
                    drawScrollBar = false;
                }
                Widgets.EndScrollView();
                LabelHeigh = 30f;
                height0 = main1.y + main1.height + 5f;
                Rect main2 = main.RightHalf();
                Rect main3 = new(main2.x, main2.y, main2.width, main2.height - LabelHeigh - 5f);
                Rect two = new(main2.x, main2.y + main2.height - LabelHeigh, main2.width, LabelHeigh);
                Widgets.DrawWindowBackground(main3);
                List<Pawn> Colonists = [];
                if (Current.Game != null && Current.Game.CurrentMap != null && Current.Game.CurrentMap.mapPawns != null)
                {
                    Colonists = Current.Game.CurrentMap.mapPawns.FreeColonists;
                }
                if (!Colonists.NullOrEmpty())
                {
                    pawn ??= Colonists.FirstOrDefault();
                    if (pawn != null)
                    {
                        if (Widgets.ButtonText(main3.TopPart(0.05f), pawn.Name.ToStringFull))
                        {
                            List<FloatMenuOption> Options = [];
                            for (int i = 0; i < Colonists.Count; i++)
                            {
                                Pawn pa = Colonists[i];
                                string now = "";
                                if (pa == pawn)
                                {
                                    now = "(Now)".Translate();
                                }
                                Options.Add(new FloatMenuOption(pa.Name.ToStringShort + now, () => { pawn = pa; ReDrawPawnTexture = true; }));
                            }
                            Find.WindowStack.Add(new FloatMenu(Options));
                        }
                        if (choose != null)
                        {
                            if (apparel == null || apparel.def != choose)
                            {
                                apparel = HATweakerUtility.NewApparel(choose);
                                apparel.SetStyleDef(chooseStyle);
                            }
                            if (apparel != null && ReDrawPawnTexture)
                            {
                                try
                                {
                                    ShowPawnGraphic = true;
                                    HATweakerUtility.DrawPawnCacheWithApparel(pawn, apparel, new Vector2(main2.width, main2.height), direction, out HATweakerCache.texture);
                                    ShowPawnGraphic = false;
                                }
                                catch (Exception e)
                                {
                                    Log.Error(e.Message);
                                }
                                finally
                                {
                                    if (HATweakerCache.texture != null)
                                    {
                                        ReDrawPawnTexture = false;
                                    }
                                }
                            }
                            Rect main4 = two;
                            float cha = main3.height * 0.05f;
                            if (HATweakerCache.texture != null
                                && Widgets.ButtonImage(new Rect(main3.x + main3.width - cha - 1f, main3.y + cha + 1f, cha, cha), HATweakerCache.modUI, tooltip: "Show_Body_Apparel".Translate()))
                            {
                                ReDrawPawnTexture = true;
                                showBodyApparel = !showBodyApparel;
                            }
                            if (HATweakerCache.texture != null)
                            {
                                GUI.DrawTexture(main3.BottomPart(0.95f), HATweakerCache.texture);
                            }
                            if (Widgets.ButtonText(main4.LeftPart(0.32f), "←—"))
                            {
                                if (direction == Rot4.South)
                                {
                                    direction = Rot4.West;
                                }
                                else if (direction == Rot4.West)
                                {
                                    direction = Rot4.North;
                                }
                                else if (direction == Rot4.North)
                                {
                                    direction = Rot4.East;
                                }
                                else
                                {
                                    direction = Rot4.South;
                                }
                                ReDrawPawnTexture = true;
                            }
                            if (Widgets.ButtonText(main4.RightPart(0.32f), "—→"))
                            {
                                if (direction == Rot4.South)
                                {
                                    direction = Rot4.East;
                                }
                                else if (direction == Rot4.East)
                                {
                                    direction = Rot4.North;
                                }
                                else if (direction == Rot4.North)
                                {
                                    direction = Rot4.West;
                                }
                                else
                                {
                                    direction = Rot4.South;
                                }
                                ReDrawPawnTexture = true;
                            }
                            two = main4.RightPart(0.66f).LeftHalf();
                        }
                    }
                }
                else
                {
                    pawn = null;
                    HATweakerCache.texture = null;
                    GUI.Label(main3, "Into_Game".Translate(), labelStyle);
                }
                if (Mouse.IsOver(two))
                {
                    TooltipHandler.TipRegion(two, "Reset_Change_Tooltip".Translate());
                }
                if (Widgets.ButtonText(two, "Reset_Change".Translate()))
                {
                    if (data.AdvanceMode)
                    {
                        data.size = Vector2.one;
                        data.SouthOffset = Vector2.zero;
                        data.NorthOffset = Vector2.zero;
                        data.EastOffset = Vector2.zero;
                        data.WestOffset = Vector2.zero;
                        data.SouthRotation = 0f;
                        data.NorthRotation = 0f;
                        data.EastRotation = 0f;
                        data.WestRotation = 0f;
                    }
                    data.GetDrawData(true);
                    if (!HATweakerSetting.SettingData.NullOrEmpty() && HATweakerSetting.SettingData.ContainsKey(def.defName))
                    {
                        HATweakerSetting.SettingData.Remove(def.defName);
                    }
                    ReDrawPawnTexture = true;
                }

            }
        }

        private static void DrawGlobalSettings(List<ThingDef> list, Rect inRect)
        {
            Rect rect0 = inRect.BottomPart(0.95f);
            Rect one = rect0.TopPart(0.04f);
            one.width /= 3f;
            if (Widgets.ButtonText(one, "Quick_NoGraphic".Translate()))
            {
                QuickSetting(list, 0, true);
            }
            one.x += one.width;
            if (Widgets.ButtonText(one, "Quick_HideHair".Translate()))
            {
                QuickSetting(list, 1, true);
            }
            one.x += one.width;
            if (Widgets.ButtonText(one, "Quick_DisplayHair".Translate()))
            {
                QuickSetting(list, 1, false);
            }
            one.x -= 2f * one.width;
            one.width *= 3f;
            one.y += one.height + 5f;
            if (Widgets.ButtonText(one.LeftHalf(), "Quick_HideBeard".Translate()))
            {
                QuickSetting(list, 2, true);
            }
            if (Widgets.ButtonText(one.RightHalf(), "Quick_DisplayBeard".Translate()))
            {
                QuickSetting(list, 2, false);
            }
            one.y += one.height + 5f;
            if (Widgets.ButtonText(one.LeftHalf(), "Quick_Open_HideInDoor".Translate()))
            {
                QuickSetting(list, 3, true);
            }

            if (Widgets.ButtonText(one.RightHalf(), "Quick_Close_HideInDoor".Translate()))
            {
                QuickSetting(list, 3, false);
            }
            one.y += one.height + 5f;
            if (Widgets.ButtonText(one.LeftHalf(), "Quick_Open_HideNoFight".Translate()))
            {
                QuickSetting(list, 4, true);
            }
            if (Widgets.ButtonText(one.RightHalf(), "Quick_Close_HideNoFight".Translate()))
            {
                QuickSetting(list, 4, false);
            }
            one.y += one.height + 5f;
            if (Widgets.ButtonText(one.LeftHalf(), "Quick_Open_HideInBed".Translate()))
            {
                QuickSetting(list, 5, true);
            }
            if (Widgets.ButtonText(one.RightHalf(), "Quick_Close_HideInBed".Translate()))
            {
                QuickSetting(list, 5, false);
            }
            if (ModsConfig.OdysseyActive)
            {
                one.y += one.height + 5f;
                if (Widgets.ButtonText(one.LeftHalf(), "Quick_Open_HideNonVacuum".Translate()))
                {
                    QuickSetting(list, 6, true);
                }
                if (Widgets.ButtonText(one.RightHalf(), "Quick_Close_HideNonVacuum".Translate()))
                {
                    QuickSetting(list, 6, false);
                }
            }
            one.y += one.height + 5f;
            if (Widgets.ButtonText(one, "Reset_All_Setting".Translate()))
            {
                HATweakerSetting.SettingData.Clear();
                HATweakerSetting.InitSetting();
            }
            one.y += one.height + 5f;
            Widgets.DrawHighlightIfMouseover(one);
            Widgets.CheckboxLabeled(one, "Only_Colonist".Translate(), ref HATweakerSetting.WorkOnColonist);
            one.y += one.height + 5f;
            if (HATweakerSetting.WorkOnColonist)
            {
                HATweakerSetting.ConditionWorkOnColonist = false;
            }
            Widgets.DrawHighlightIfMouseover(one);            
            Widgets.CheckboxLabeled(one, "Condition_WorkOnColonist".Translate(), ref HATweakerSetting.ConditionWorkOnColonist, HATweakerSetting.WorkOnColonist);
            TooltipHandler.TipRegion(one, "Condition_Colonist_Tip".Translate());
            one.y += one.height + 5f;
            Widgets.DrawHighlightIfMouseover(one);            
            Widgets.CheckboxLabeled(one, "HideWhenNotInSpace".Translate(), ref HATweakerSetting.HideNonVacuumOnly);
            TooltipHandler.TipRegion(one, "HideWhenNotInSpace_Tip".Translate());
            one.y += one.height + 5f;
            Widgets.DrawHighlightIfMouseover(one);
            Widgets.CheckboxLabeled(one, "useIsColonistCache".Translate(), ref HATweakerSetting.useIsColonistCache,true);
            TooltipHandler.TipRegion(one, "Rewiting...");
            one.y += one.height + 5f;
            Widgets.Label(one, "Global_Layer_Offset".Translate() + ":" + HATweakerSetting.BaseLayerOffset.ToString("f4"));
            one.y += one.height + 5f;
            if (ABGuiExtensions.HorizontalSlider(one.LeftPart(0.85f), ref HATweakerSetting.BaseLayerOffset, -0.05f, 0.05f, 0.0001f))
            {
                try
                {
                    foreach (var data in HATweakerSetting.SettingData.Values)
                    {
                        if (data == null)
                        {
                            continue;
                        }
                        data.GetDrawData(true);
                        if (data.ChildrenData.NullOrEmpty())
                        {
                            continue;
                        }
                        foreach (var child in data.ChildrenData.Values)
                        {
                            if (child != null)
                            {
                                child.GetDrawData(true);
                            }
                        }
                    }
                }
                catch (Exception e)
                {
                    Log.Error(e.ToString());
                }

            }
            if (Widgets.ButtonText(one.RightPart(0.13f), "Reset".Translate()))
            {
                HATweakerSetting.BaseLayerOffset = 0f;
            }
            one.y += one.height + 5f;
            Widgets.DrawHighlightIfMouseover(one);
            Widgets.CheckboxLabeled(one, "Enable_Experimental".Translate(), ref HATweakerSetting.enableExperimental);
            TooltipHandler.TipRegion(one, "Enable_Experimental_Tip".Translate());

        }

        private static void QuickSetting(List<ThingDef> list, int a, bool on)
        {
            for (int i = 0; i < list.Count; i++)
            {
                ThingDef def = list[i];
                bool isHeadApparel = HATweakerUtility.IsHeadApparel(def);
                if (HATweakerSetting.SettingData.TryGetValue(def.defName, out HATweakerSetting.HATSettingData data))
                {
                    QuickSetSingleData(ref data, a, on, isHeadApparel);
                    if (!data.ChildrenData.NullOrEmpty())
                    {
                        var keys = data.ChildrenData.Keys.ToList();
                        for (int k = 0; k < keys.Count; k++)
                        {
                            string key = keys[k];
                            var child = data.ChildrenData[key];
                            QuickSetSingleData(ref child, a, on, isHeadApparel);
                            data.ChildrenData[key] = child;
                        }
                    }
                }
            }
            ResolveAllApparelGraphics();
        }

        private static void QuickSetSingleData(ref HATweakerSetting.HATSettingData data, int a, bool on, bool isHeadApparel)
        {
            if (a == 0)
            {
                if (isHeadApparel)
                {
                    data.NoGraphic = on;
                }
            }
            else
            {
                data.NoGraphic = false;
                switch (a)
                {
                    case 1:
                        data.NoHair = on;
                        break;
                    case 2:
                        data.NoBeard = on;
                        break;
                    case 3:
                        data.HideInDoor = on;
                        break;
                    case 4:
                        data.HideNoFight = on;
                        break;
                    case 5:
                        data.HideInBed = on;
                        break;
                    case 6:
                        data.HideNonVacuum = on;
                        break;
                }
            }
        }

        private static void DrawPatchSettings(Rect inRect)
        {
            float LabelHeigh = 30f;
            Rect rect0 = inRect.BottomPart(0.95f);
            Dictionary<int, string> dict = HATweakerCache.alienCompatible.AllAddons;
            var textures = HATweakerCache.alienCompatible.textures;
            bool hasTextures = !textures.NullOrEmpty();
            Widgets.DrawWindowBackground(rect0);
            float wi = (rect0.width - 36f) / 4;
            Rect rect00 = new(rect0.x + 5f, rect0.y + 5f, wi - 5f, LabelHeigh);
            Widgets.DrawLineHorizontal(rect0.x, rect00.y + LabelHeigh, rect0.width, Color.grey);
            Widgets.Label(rect00, "Race".Translate());
            Widgets.DrawLineVertical(rect00.x + rect00.width, rect0.y, LabelHeigh + 5);
            rect00.x += wi;
            Widgets.Label(rect00, "Name".Translate());
            Widgets.DrawLineVertical(rect00.x + rect00.width, rect0.y, LabelHeigh + 5);
            rect00.x += wi;
            Widgets.Label(rect00, "Path".Translate());
            Widgets.DrawLineVertical(rect00.x + rect00.width, rect0.y, LabelHeigh + 5);
            rect00.x += wi;
            rect00.width = wi / 2 - 5f;
            Widgets.Label(rect00, "With_Hair".Translate());
            Widgets.DrawLineVertical(rect00.x + rect00.width, rect0.y, LabelHeigh + 5);
            rect00.x += wi / 2;
            Widgets.Label(rect00, "With_Beard".Translate());
            Widgets.DrawLineVertical(rect00.x + rect00.width, rect0.y, LabelHeigh + 5);
            if (!dict.NullOrEmpty())
            {
                Rect outRect = new(rect0.x + 5f, rect0.y + LabelHeigh + 10f, rect0.width - 10f, rect0.height - LabelHeigh - 20f);
                Rect viewRect = new(0, 0, outRect.width - 26f, (LabelHeigh + 5f) * dict.Count + 3f);
                Rect rect1 = new(0, 0f, viewRect.width / 4, LabelHeigh);
                Rect iconLoc = new(0, 0, rect1.width * 3, LabelHeigh);
                Widgets.BeginScrollView(outRect, ref loc, viewRect, true);
                int index = 0;
                foreach (int dictKey in dict.Keys)
                {
                    string disc = dict[dictKey];
                    if (quickSearch.filter.Matches(disc))
                    {
                        index++;
                        if (hasTextures && textures.TryGetValue(dictKey, out var tex) && !tex.NullOrEmpty())
                        {
                            if (Mouse.IsOver(iconLoc))
                            {
                                Vector2 v;
                                int co = tex.Count;
                                if (co > 2)
                                {
                                    v = new Vector2(200, 200);
                                }
                                else if (co == 1)
                                {
                                    v = new Vector2(100, 100);
                                }
                                else
                                {
                                    v = new Vector2(200, 100);
                                }
                            }
                        }
                        string[] strings = disc.Split('|');
                        for (int i = 0; i < 3; i++)
                        {
                            if (strings.Length > i)
                            {
                                Widgets.Label(rect1, strings[i]);
                                rect1.x += rect1.width;
                            }
                        }
                        if (Widgets.RadioButton(rect1.x + rect1.width / 4 - 17f, rect1.y, (!HATweakerSetting.WithHair.NullOrEmpty()) && HATweakerSetting.WithHair.Contains(disc)))
                        {
                            if ((!HATweakerSetting.WithHair.NullOrEmpty()) && HATweakerSetting.WithHair.Contains(disc))
                            {
                                HATweakerSetting.WithHair.Remove(disc);
                            }
                            else
                            {
                                HATweakerSetting.WithHair ??= [];
                                HATweakerSetting.WithHair.Add(disc);
                            }
                        }
                        if (Widgets.RadioButton(rect1.x + rect1.width * 3 / 4 - 17f, rect1.y, (!HATweakerSetting.WithBeard.NullOrEmpty()) && HATweakerSetting.WithBeard.Contains(disc)))
                        {
                            if ((!HATweakerSetting.WithBeard.NullOrEmpty()) && HATweakerSetting.WithBeard.Contains(disc))
                            {
                                HATweakerSetting.WithBeard.Remove(disc);
                            }
                            else
                            {
                                HATweakerSetting.WithBeard ??= [];
                                HATweakerSetting.WithBeard.Add(disc);
                            }
                        }
                        rect1.x = 0;
                        rect1.y += (LabelHeigh + 5f);
                        iconLoc.y += (LabelHeigh + 5f);
                    }
                }
                if (index == 0)
                {
                    quickSearch.noResultsMatched = true;
                }
                else
                {
                    quickSearch.noResultsMatched = false;
                }
                Widgets.EndScrollView();
            }
        }
        private static void Reset()
        {
            pawn = null;
            apparel = null;
            HATweakerCache.texture = null;
            ReDrawPawnTexture = true;
            reFliter = true;
        }
        public static void WriteSettings()
        {
            Reset();
            ResolveAllApparelGraphics();
        }

        public static void ResolveAllApparelGraphics()
        {
            if (Current.Game == null || Current.Game.CurrentMap == null)
            {
                return;
            }
            Map map = Current.Game.CurrentMap;
            var allPawns = map.mapPawns?.AllPawns;
            if (allPawns != null && !allPawns.NullOrEmpty())
            {
                for (int i = 0; i < allPawns.Count; i++)
                {
                    Pawn p = allPawns[i];
                    if (p.apparel != null && p.apparel.AnyApparel)
                    {
                        p.Drawer?.renderer?.SetAllGraphicsDirty();
                    }
                }
            }

        }
    }

    public class BasicSettingUnit : ICullScrollViewUnit
    {
        public float Height => unitHeight;

        public string Title => def.label;
        readonly ThingDef def;
        bool hasStyles = false;
        static bool OdysseyActive = false;
        float pictureHight = 60;
        float LabelHeigh = 30;
        float unitHeight = 90;
        float controlUnitWidth = 30;
        float width = 90;
        Action Action;
        static readonly Color color0 = new ColorInt(40, 48, 48).ToColor;
        static readonly Color color1 = new ColorInt(32, 32, 32).ToColor;
        static readonly Color color2 = new ColorInt(16, 16, 16).ToColor;
        static readonly GUIStyle TextMidCenter = ABGuiExtensions.GetTextStyle(TextAnchor.MiddleCenter);
        public BasicSettingUnit(float InnerWidth, ThingDef def, Action action = null)
        {
            this.def = def;
            if (ModsConfig.OdysseyActive)
            {
                OdysseyActive = true;
            }
            if (ModsConfig.IdeologyActive && def.CanBeStyled() && !def.RelevantStyleCategories.NullOrEmpty() && !HATweakerUtility.GetThingStyleDefs(def).NullOrEmpty())
            {
                hasStyles = true;
            }
            if (OdysseyActive || hasStyles)
            {
                unitHeight = 120f;
            }
            pictureHight = unitHeight - LabelHeigh;
            width = InnerWidth;
            controlUnitWidth = (width - pictureHight) / 3f;
            if (action == null)
            {
                Action = SettingsWindowContents.ResolveAllApparelGraphics;
            }
            else
            {
                Action = action;
            }
        }
        public void Draw(Rect inRect)
        {
            HATweakerSetting.SingleInit(def);
            Rect Lr = new(inRect.x, inRect.y, width, LabelHeigh);
            Rect pr = new(inRect.x, inRect.y + LabelHeigh, pictureHight, pictureHight);
            Rect cr = new(inRect.x + pictureHight, inRect.y + LabelHeigh, controlUnitWidth, LabelHeigh);
            if (HATweakerSetting.SettingData.TryGetValue(def.defName, out var data))
            {
                Widgets.DrawBoxSolid(Lr, color1);
                GUI.Label(Lr, def.label, TextMidCenter);
                Texture icon = def.uiIcon;
                Widgets.DrawBoxSolid(pr, color2);
                if (icon != null)
                {
                    GUI.DrawTexture(pr, icon);
                }
                else
                {
                    GUI.Label(pr, "No Icon", TextMidCenter);
                }
                int controlCount = 6;
                if (OdysseyActive)
                {
                    controlCount = 7;
                }
                Rect hl = new(cr.x, cr.y + cr.height, cr.width * 3, 1f);
                Color curColor = GUI.color;
                GUI.color = color0;
                GUI.DrawTexture(hl, BaseContent.WhiteTex);
                hl.y += cr.height;
                GUI.DrawTexture(hl, BaseContent.WhiteTex);
                hl.height = (controlCount > 6 ? 3f : 2f) * cr.height;
                hl.y = cr.y;
                hl.width = 1f;
                hl.x = cr.x + cr.width;
                GUI.DrawTexture(hl, BaseContent.WhiteTex);
                hl.x += cr.width;
                hl.height = 2 * cr.height;
                GUI.DrawTexture(hl, BaseContent.WhiteTex);
                hl.x += cr.width;
                GUI.DrawTexture(hl, BaseContent.WhiteTex);
                GUI.color = curColor;
                for (int i = 0; i < controlCount; i++)
                {
                    bool value = data.SettingValue(i);
                    if (Widgets.RadioButtonLabeled(cr, SettingsWindowContents.SettingValueString(i), value))
                    {
                        data.SettingValue(i) = !value;
                        Action?.Invoke();
                    }
                    if (i == 0 && value)
                    {
                        break;
                    }
                    if ((i + 1) % 3 == 0)
                    {
                        cr.x = inRect.x + pictureHight;
                        cr.y += LabelHeigh;
                    }
                    else
                    {
                        cr.x += controlUnitWidth;
                    }
                }
                if (hasStyles)
                {
                    cr.width *= controlCount > 6 ? 2f : 3f;
                    GUI.Label(cr, "GoToADV".Translate(), TextMidCenter);
                }

            }
            Widgets.DrawBox(inRect);
        }
    }
}
