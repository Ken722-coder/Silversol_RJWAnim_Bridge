using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace SilversolRJWAnimBridge
{
    [StaticConstructorOnStartup]
    public static class BridgeBootstrap
    {
        // Known Workshop IDs / folder names of your 6 Silversol mods
        private static readonly HashSet<string> SilversolKeywords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "maidnoid",
            "azurtrail",
            "magnafortress",
            "magna fortress",
            "sortielion",
            "stormmarina",
            "steelvivian",
            "silversol"
        };

        static BridgeBootstrap()
        {
            var harmony = new Harmony("local.silversol.rjwanimbridge");
            harmony.PatchAll(Assembly.GetExecutingAssembly());

            // Dynamically patch RJW Animations 2.0 & ElToro mod checks if loaded
            PatchRJWAndElToro(harmony);

            Log.Message("[SilversolRJWAnimBridge] Loaded v2. Silversol mechanoids enabled for RJW Animations 2.0 & ElToro mods without race changes.");
        }

        public static bool IsSilversolMech(Pawn pawn)
        {
            if (pawn?.def == null) return false;
            if (pawn.RaceProps == null || !pawn.RaceProps.IsMechanoid) return false;

            string modId = pawn.def.modContentPack?.PackageId ?? "";
            string modName = pawn.def.modContentPack?.Name ?? "";
            string defName = pawn.def.defName ?? "";

            foreach (var kw in SilversolKeywords)
            {
                if (modId.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    modName.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    defName.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            return false;
        }

        private static void PatchRJWAndElToro(Harmony harmony)
        {
            // Target Rimworld Animations 2.0, RJW core, and ElToro utility classes dynamically
            string[] targetTypes = new[]
            {
                "Rimworld_Animations.AnimationUtility",
                "Rimworld_Animations.GroupAnimationDef",
                "rjw.xxx",
                "ElToro.Anims.AnimationUtility",
                "ElToro.BAddon.BestialityHelper",
                "ElToro.BAddon.BAddonUtility",
                "ElToro_BAddon.BestialityHelper"
            };

            string[] targetMethodNames = new[]
            {
                "can_do_loving",
                "can_do_anim",
                "is_human",
                "IsHuman",
                "CanParticipate",
                "IsValidHuman",
                "IsValidPartner",
                "CanDoBestiality"
            };

            foreach (var typeName in targetTypes)
            {
                var type = AccessTools.TypeByName(typeName);
                if (type == null) continue;

                foreach (var methodName in targetMethodNames)
                {
                    var method = AccessTools.Method(type, methodName, new[] { typeof(Pawn) });
                    if (method != null && method.ReturnType == typeof(bool))
                    {
                        harmony.Patch(method, postfix: new HarmonyMethod(typeof(BridgeBootstrap), nameof(AllowSilversolPostfix)));
                        Log.Message($"[SilversolRJWAnimBridge] Patched {typeName}.{method.Name}");
                    }
                }
            }

            // Fallback: scan any loaded ElToro assembly for bool methods taking a single Pawn parameter
            // named with human/valid/can/anim/bestiality keywords
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                string asmName = assembly.GetName().Name ?? "";
                if (asmName.IndexOf("ElToro", StringComparison.OrdinalIgnoreCase) < 0)
                    continue;

                Type[] types;
                try
                {
                    types = assembly.GetTypes();
                }
                catch
                {
                    continue;
                }

                foreach (var t in types)
                {
                    foreach (var m in t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static))
                    {
                        if (m.ReturnType != typeof(bool)) continue;
                        var p = m.GetParameters();
                        if (p.Length != 1 || p[0].ParameterType != typeof(Pawn)) continue;

                        string mn = m.Name.ToLowerInvariant();
                        if (mn.Contains("human") || mn.Contains("can_") || mn.Contains("isvalid"))
                        {
                            try
                            {
                                harmony.Patch(m, postfix: new HarmonyMethod(typeof(BridgeBootstrap), nameof(AllowSilversolPostfix)));
                                Log.Message($"[SilversolRJWAnimBridge] Dynamically patched ElToro: {t.FullName}.{m.Name}");
                            }
                            catch
                            {
                                // Skip unpatchable/generic methods safely
                            }
                        }
                    }
                }
            }
        }

        public static void AllowSilversolPostfix(Pawn pawn, ref bool __result)
        {
            if (!__result && IsSilversolMech(pawn))
            {
                __result = true;
            }
        }
    }
}
