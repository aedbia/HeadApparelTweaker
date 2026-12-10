using ABEasyLib;
using HarmonyLib;
using RimWorld;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Verse;
using static Verse.DrawData;

namespace HeadApparelTweaker
{
    public class HATweakerSetting : ModSettings
    {
#pragma warning disable CA2211 // 非常量字段应当不可见
        public static Dictionary<string, HATSettingData> SettingData = [];
        public static bool WorkOnColonist = true;
        public static bool ConditionWorkOnColonist = false;
        public static bool HideNonVacuumOnly = true;
        public static bool useIsColonistCache = false;
        public static List<string> WithHair = [];
        public static List<string> WithBeard = [];
        internal static float BaseLayerOffset = 0;
        internal static bool enableExperimental = false;
#pragma warning restore CA2211 // 非常量字段应当不可见
        public override void ExposeData()
        {
            Scribe_Values.Look(ref WorkOnColonist, "WorkOnColonist", true);
            Scribe_Values.Look(ref ConditionWorkOnColonist, "ConditionWorkOnColonist", false);
            Scribe_Values.Look(ref HideNonVacuumOnly, "HideNonVacuumOnly", true);
            Scribe_Values.Look(ref useIsColonistCache, "useIsColonistCache", false);
            Scribe_Values.Look(ref enableExperimental, "enableExperimental", false);
            Scribe_Collections.Look(ref WithHair, "WithHair");
            Scribe_Collections.Look(ref WithBeard, "WithBeard");
            ABScribeExtensions.Look(ref BaseLayerOffset, "BaseLayerOffset", 4, 0, true);
            ABScribeExtensions.LookDeep(ref SettingData, "HATData");

        }

        public static void InitSetting()
        {
            if (HATweakerCache.HeadApparel.NullOrEmpty())
            {
                return;
            }
            for (int i = 0; i < HATweakerCache.HeadApparel.Count; i++)
            {
                ThingDef def = HATweakerCache.HeadApparel[i];
                SingleInit(def);
            }
        }

        public static void SingleInit(ThingDef def)
        {
            if (!def.IsApparel || def.apparel == null || def.defName.NullOrEmpty())
            {
                return;
            }
            SettingData ??= [];
            bool a = false;
            bool b = false;
            string defName = def.defName;
            bool c = !def.apparel.renderSkipFlags.NullOrEmpty();
            if (c)
            {
                a = def.apparel.renderSkipFlags.Contains(RenderSkipFlagDefOf.Hair);
                b = def.apparel.renderSkipFlags.Contains(RenderSkipFlagDefOf.Beard);
            }
            else
            {
                if (!def.apparel.bodyPartGroups.NullOrEmpty())
                {
                    b = def.apparel.bodyPartGroups.Contains(BodyPartGroupDefOf.FullHead);
                    a = b || def.apparel.bodyPartGroups.Contains(BodyPartGroupDefOf.UpperHead);
                }
            }
            if (!SettingData.TryGetValue(defName, out HATSettingData value) || value == null)
            {
                SettingData.SetOrAdd(defName, new HATSettingData()
                {
                    NoHair = a,
                    NoBeard = b,
                });

            }
            SettingData[defName].def = def;
            SettingData[defName].DefaultNoHair = a;
            SettingData[defName].DefaultNoBeard = b;
            SettingData[defName].DefaultNoEyes = c && b;
            SettingData[defName].GetDrawData();
            if (ModsConfig.IdeologyActive)
            {
                List<ThingStyleDef> styles = HATweakerUtility.GetThingStyleDefs(def);
                if (styles.NullOrEmpty())
                {
                    return;
                }
                if (SettingData[defName].ChildrenData == null)
                {
                    SettingData[defName].ChildrenData = [];
                }
                for (int i = 0; i < styles.Count; i++)
                {
                    string styleName = styles[i].defName;

                    if (!SettingData[defName].ChildrenData.TryGetValue(styleName, out HATSettingData value1) || value1 == null)
                    {
                        SettingData[defName].ChildrenData.SetOrAdd(styleName, new HATSettingData()
                        {
                            NoHair = a,
                            NoBeard = b
                        });
                    }
                    SettingData[defName].ChildrenData[styleName].def = def;
                    SettingData[defName].ChildrenData[styleName].DefaultNoHair = a;
                    SettingData[defName].ChildrenData[styleName].DefaultNoBeard = b;
                    SettingData[defName].ChildrenData[styleName].DefaultNoEyes = c && b;
                    SettingData[defName].ChildrenData[styleName].GetDrawData();
                }
            }
        }

        public static bool TryGetApparelDataWithPawn(Apparel apparel, out HATSettingData settingData)
        {
            if (!SettingData.TryGetValue(apparel.def.defName, out HATSettingData data))
            {
                settingData = null;
                return false;
            }

            if (ModsConfig.IdeologyActive && !data.UseDefault && !data.ChildrenData.NullOrEmpty()
                && apparel.StyleDef != null && data.ChildrenData.TryGetValue(apparel.StyleDef.defName, out HATSettingData styleData)
                && !styleData.UseDefault)
            {
                settingData = styleData;
            }
            else
            {
                settingData = data;
            }
            return true;
        }

        public static bool NeedRedrawApparels()
        {
            /*if ()
            {

            }*/
            return true;
        }

        public class HATSettingData : IExposable
        {
            internal ThingDef def;
            public Dictionary<string, HATSettingData> ChildrenData = [];
            public bool UseDefault = true;
            public Vector2 size = Vector2.one;
            public Vector2 NorthOffset = Vector2.zero;
            public Vector2 SouthOffset = Vector2.zero;
            public Vector2 EastOffset = Vector2.zero;
            public Vector2 WestOffset = Vector2.zero;
            public float NorthRotation = 0;
            public float SouthRotation = 0;
            public float EastRotation = 0;
            public float WestRotation = 0;
            public float LayerOffset = 0;
            public bool NoGraphic = false;
            public bool NoHair = false;
            public bool DefaultNoHair = false;
            public bool NoBeard = false;
            public bool DefaultNoBeard = false;
            public bool HideInDoor = false;
            public bool HideNoFight = false;
            public bool HideInBed = false;
            public bool HideNonVacuum = false;
            public bool AdvanceMode = false;
            public bool DefaultNoEyes = false;
            public DrawData drawData;
            private bool hasDataOffsetValue = false;
            private bool hasDataRotationValue = false;
            List<Vector3> dataOffsetValues = [Vector3.zero, Vector3.zero, Vector3.zero, Vector3.zero];
            List<float> dataRotationValues = [0, 0, 0, 0];
            private readonly static FieldInfo drawDataDefault = AccessTools.Field(typeof(DrawData), "defaultData");
            private readonly static FieldInfo drawDataNorth = AccessTools.Field(typeof(DrawData), "dataNorth");
            private readonly static FieldInfo drawDataEast = AccessTools.Field(typeof(DrawData), "dataEast");
            private readonly static FieldInfo drawDataSouth = AccessTools.Field(typeof(DrawData), "dataSouth");
            private readonly static FieldInfo drawDataWest = AccessTools.Field(typeof(DrawData), "dataWest");
            private readonly static FieldInfo typeScales = AccessTools.Field(typeof(DrawData), "bodyTypeScales");

            public void ExposeData()
            {
                if ((Scribe.mode == LoadSaveMode.Saving && !ChildrenData.NullOrEmpty()) || Scribe.mode == LoadSaveMode.LoadingVars)
                {
                    Scribe_Collections.Look(ref ChildrenData, "ChildrenData", LookMode.Value, LookMode.Deep);
                }
                Scribe_Values.Look(ref NoGraphic, "NoGraphic", false);
                Scribe_Values.Look(ref UseDefault, "UseDefault", true);
                Scribe_Values.Look(ref NoHair, "NoHair", DefaultNoHair, true);
                Scribe_Values.Look(ref NoBeard, "NoBeard", DefaultNoBeard, true);
                Scribe_Values.Look(ref AdvanceMode, "AdvanceMode", false);
                Scribe_Values.Look(ref HideNoFight, "HideNoFight", false);
                Scribe_Values.Look(ref HideInDoor, "HideInDoor", false);
                Scribe_Values.Look(ref HideInBed, "HideInBed", false);
                Scribe_Values.Look(ref HideNonVacuum, "HideNonVacuum", false);
                ABScribeExtensions.Look(ref size, "size", 2, Vector2.one);
                ABScribeExtensions.Look(ref SouthOffset, "SouthOffset", 2);
                ABScribeExtensions.Look(ref NorthOffset, "NorthOffset", 2);
                ABScribeExtensions.Look(ref EastOffset, "EastOffset", 2);
                ABScribeExtensions.Look(ref WestOffset, "WestOffset", 2);
                ABScribeExtensions.Look(ref SouthRotation, "SouthRotation", 0);
                ABScribeExtensions.Look(ref NorthRotation, "NorthRotation", 0);
                ABScribeExtensions.Look(ref EastRotation, "EastRotation", 0);
                ABScribeExtensions.Look(ref WestRotation, "WestRotation", 0);
                ABScribeExtensions.Look(ref LayerOffset, "LayerOffset", 4);
            }

            public DrawData GetDrawData(bool reGet = false)
            {
                if (drawData == null || reGet)
                {
                    CreateDrawData();
                }
                return drawData;
            }
            private void CreateDrawData()
            {
                DrawData draw0 = def?.apparel?.drawData;
                if (drawDataDefault == null || drawDataNorth == null || drawDataEast == null || drawDataSouth == null || drawDataWest == null || typeScales == null)
                    return;

                drawData = new DrawData();
                RotationalData defaultD;
                RotationalData? northSrc;
                RotationalData? eastSrc;
                RotationalData? southSrc;
                RotationalData? westSrc;
                if (draw0 != null)
                {
                    var ts = typeScales.GetValue(draw0);
                    defaultD = HATweakerUtility.IsRotationData<RotationalData>(drawDataDefault.GetValue(draw0));
                    northSrc = HATweakerUtility.IsRotationData<RotationalData?>(drawDataNorth.GetValue(draw0));
                    eastSrc = HATweakerUtility.IsRotationData<RotationalData?>(drawDataEast.GetValue(draw0));
                    southSrc = HATweakerUtility.IsRotationData<RotationalData?>(drawDataSouth.GetValue(draw0));
                    westSrc = HATweakerUtility.IsRotationData<RotationalData?>(drawDataWest.GetValue(draw0));

                    typeScales.SetValue(drawData, ts);
                    drawData.scale = draw0.scale;
                    drawData.childScale = draw0.childScale;
                    drawData.useBodyPartAnchor = draw0.useBodyPartAnchor;
                    drawData.scaleOffsetByBodySize = draw0.scaleOffsetByBodySize;
                }
                else
                {
                    defaultD = new RotationalData();
                    northSrc = new RotationalData() { rotation = Rot4.North };
                    eastSrc = new RotationalData() { rotation = Rot4.East };
                    southSrc = new RotationalData() { rotation = Rot4.South };
                    westSrc = new RotationalData() { rotation = Rot4.West };
                }

                drawDataDefault.SetValue(drawData, defaultD);
                drawDataNorth.SetValue(drawData, BuildRotationData(northSrc ?? defaultD, Rot4.North));
                drawDataEast.SetValue(drawData, BuildRotationData(eastSrc ?? defaultD, Rot4.East));
                drawDataSouth.SetValue(drawData, BuildRotationData(southSrc ?? defaultD, Rot4.South));
                drawDataWest.SetValue(drawData, BuildRotationData(westSrc ?? defaultD, Rot4.West));

                RotationalData BuildRotationData(RotationalData src, Rot4? rot = null)
                {
                    var result = new RotationalData
                    {
                        rotation = rot,
                        flip = src.flip,
                        layer = src.layer
                    };

                    var offsetAdd = rot.HasValue ? GetOffset(rot.Value) : Vector3.zero;
                    if (src.offset.HasValue)
                    {
                        var o = src.offset.Value;
                        hasDataOffsetValue = true;
                        if (rot.HasValue && dataOffsetValues.Count == 4)
                            dataOffsetValues[rot.Value.AsInt] = new Vector3(o.x, o.y, o.z);
                        result.offset = new Vector3(o.x + offsetAdd.x, o.y + offsetAdd.y, o.z + offsetAdd.z);
                    }
                    else
                    {
                        result.offset = new Vector3(offsetAdd.x, offsetAdd.y, offsetAdd.z);
                    }

                    var rotAdd = rot.HasValue ? GetRotation(rot.Value) : 0f;
                    if (src.rotationOffset.HasValue)
                    {
                        var f = src.rotationOffset.Value;
                        hasDataRotationValue = true;
                        if (rot.HasValue && dataRotationValues.Count == 4)
                            dataRotationValues[rot.Value.AsInt] = f;
                        result.rotationOffset = f + rotAdd;
                    }
                    else
                    {
                        result.rotationOffset = rotAdd;
                    }

                    if (src.pivot.HasValue)
                    {
                        var p = src.pivot.Value;
                        result.pivot = new Vector2(p.x, p.y);
                    }

                    return result;
                }
            }

            public bool CanDraw(Pawn pawn)
            {
                if (pawn == null)
                {
                    return false;
                }
                if (NoGraphic)
                {
                    return false;
                }
                else
                {
                    if ((!WorkOnColonist) && ConditionWorkOnColonist && !HATweakerCache.IsColonist(pawn))
                    {
                        return true;
                    }
                    if (HideInBed && pawn.InBed())
                    {
                        return false;
                    }
                    else
                    {
                        if (HideNoFight && pawn.Drafted)
                        {
                            return true;
                        }
                        var map = pawn.MapHeld;
                        IntVec3 pos = pawn.Position;
                        bool canWork = map != null && pos.InBounds(map);
                        if (canWork)
                        {
                            if (HideInDoor && pos.UsesOutdoorTemperature(map))
                            {
                                return true;
                            }
                            if (ModsConfig.OdysseyActive)
                            {
                                if (map.Biome.inVacuum)
                                {
                                    if (HideNonVacuum)
                                    {
                                        return pos.GetVacuum(map) >= 0.5f;
                                    }
                                }
                                else if (HideNonVacuum && HideNonVacuumOnly)
                                {
                                    return false;
                                }
                            }
                        }
                        return !(HideInDoor || HideNoFight);
                    }
                }
            }

            public Vector3 GetOffset(Rot4 headFace)
            {
                Vector2 offset = Vector2.zero;
                switch (headFace.AsInt)
                {
                    case Rot4.NorthInt:
                        offset = NorthOffset;
                        break;
                    case Rot4.EastInt:
                        offset = EastOffset;
                        break;
                    case Rot4.SouthInt:
                        offset = SouthOffset;
                        break;
                    case Rot4.WestInt:
                        offset = WestOffset;
                        break;
                }
                return new Vector3(offset.x, LayerOffset + BaseLayerOffset, offset.y);
            }
            public void SetOffset(Rot4 headFace)
            {
                if (drawData != null)
                {
                    FieldInfo fieldInfo = null;
                    switch (headFace.AsInt)
                    {
                        case 0:
                            fieldInfo = drawDataNorth;
                            break;
                        case 1:
                            fieldInfo = drawDataEast;
                            break;
                        case 2:
                            fieldInfo = drawDataSouth;
                            break;
                        case 3:
                            fieldInfo = drawDataWest;
                            break;
                    }
                    if (fieldInfo != null)
                    {
                        var va0 = (RotationalData?)fieldInfo.GetValue(drawData);
                        RotationalData va;
                        if (va0 == null || !va0.HasValue)
                        {
                            va = new RotationalData()
                            {
                                rotation = headFace
                            };
                        }
                        else
                        {
                            va = va0.Value;
                        }
                        var o = GetOffset(headFace);
                        if (hasDataOffsetValue)
                        {
                            va.offset = o + dataOffsetValues[headFace.AsInt];
                        }
                        else
                        {
                            va.offset = o;
                        }
                        fieldInfo.SetValue(drawData, va);
                    }
                }
                //var va = rotationalDatas[headFace.AsInt];



            }
            public float GetRotation(Rot4 headFace)
            {
                float a = 0;
                switch (headFace.AsInt)
                {
                    case 0:
                        a = NorthRotation;
                        break;
                    case 1:
                        a = EastRotation;
                        break;
                    case 2:
                        a = SouthRotation;
                        break;
                    case 3:
                        a = WestRotation;
                        break;
                }
                float b = a;
                return b;
            }
            public void SetRotation(Rot4 headFace)
            {
                FieldInfo fieldInfo = null;
                switch (headFace.AsInt)
                {
                    case 0:
                        fieldInfo = drawDataNorth;
                        break;
                    case 1:
                        fieldInfo = drawDataEast;
                        break;
                    case 2:
                        fieldInfo = drawDataSouth;
                        break;
                    case 3:
                        fieldInfo = drawDataWest;
                        break;
                }
                if (fieldInfo != null)
                {
                    var va0 = (RotationalData?)fieldInfo.GetValue(drawData);
                    RotationalData va;
                    if (va0 == null || !va0.HasValue)
                    {
                        va = new RotationalData()
                        {
                            rotation = headFace
                        };
                    }
                    else
                    {
                        va = va0.Value;
                    }
                    var o = GetRotation(headFace);
                    if (hasDataRotationValue)
                    {
                        va.rotationOffset = o + dataRotationValues[headFace.AsInt];
                    }
                    else
                    {
                        va.rotationOffset = o;
                    }
                    fieldInfo.SetValue(drawData, va);
                }

            }

            public ref bool SettingValue(int index)
            {
                switch (index)
                {
                    case 0:
                        return ref NoGraphic;
                    case 1:
                        return ref NoHair;
                    case 2:
                        return ref NoBeard;
                    case 3:
                        return ref HideInDoor;
                    case 4:
                        return ref HideNoFight;
                    case 5:
                        return ref HideInBed;
                    case 6:
                        return ref HideNonVacuum;
                    default:
                        throw new IndexOutOfRangeException("Invalid index for SettingValue: " + index);
                }
            }
        }
    }
}
