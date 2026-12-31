using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace SilversolRJWAnimBridge
{
    [StaticConstructorOnStartup]
    public static class BridgeMod
    {
        // Add any extra Silversol or DMS - Synthetic defName substrings here if needed
        private static readonly string[] TargetRaceKeywords =
        {
            "Silversol",
            "DMS_Synthetic",
            "DMS_Synthroid",
            "DMS_BigSister",
            "DMS_Lady",
            "DMS_Maiden"
        };

        // RJW bionic/artificial part defNames (won't crash if missing)
        private static readonly string[] DefaultVaginaDefs = { "BionicVagina", "HydraulicVagina", "Vagina" };
        private static readonly string[] DefaultBreastDefs = { "BionicBreasts", "HydraulicBreasts", "Breasts" };
        private static readonly string[] DefaultAnusDefs   = { "BionicAnus", "HydraulicAnus", "Anus" };

        static BridgeMod()
        {
            var harmony = new Harmony("com.user.silversol.rjw.animbridge");

            // 1. Patch RJW eligibility checks if RJW is loaded
            TryPatchMethod(harmony, "rjw.xxx", "can_do_loving",
                postfix: new HarmonyMethod(typeof(BridgeMod), nameof(AllowTargetMechPostfix)));
            TryPatchMethod(harmony, "rjw.xxx", "is_human",
                postfix: new HarmonyMethod(typeof(BridgeMod), nameof(AllowTargetMechPostfix)));
            TryPatchMethod(harmony, "rjw.xxx", "is_mechanoid",
                postfix: null); // kept intact so they remain mechanoids

            // 2. Patch Pawn.SpawnSetup to auto-add bionic parts on spawn/load
            var spawnSetup = AccessTools.Method(typeof(Pawn), nameof(Pawn.SpawnSetup), new[] { typeof(Map), typeof(bool) });
            if (spawnSetup != null)
            {
                harmony.Patch(spawnSetup, postfix: new HarmonyMethod(typeof(BridgeMod), nameof(OnPawnSpawnSetup)));
            }

            Log.Message("[SilversolRJWAnimBridge] Loaded with Silversol + DMS Synthetic support & auto-bionic parts.");
        }

        private static void TryPatchMethod(Harmony harmony, string typeName, string methodName, HarmonyMethod prefix = null, HarmonyMethod postfix = null)
        {
            try
            {
                Type type = AccessTools.TypeByName(typeName);
                if (type == null) return;

                MethodInfo method = AccessTools.Method(type, methodName);
                if (method == null) return;

                harmony.Patch(method, prefix: prefix, postfix: postfix);
            }
            catch (Exception ex)
            {
                Log.Warning($"[SilversolRJWAnimBridge] Could not patch {typeName}.{methodName}: {ex.Message}");
            }
        }

        public static bool IsTargetMech(Pawn pawn)
        {
            if (pawn?.def?.defName == null) return false;
            string name = pawn.def.defName;
            for (int i = 0; i < TargetRaceKeywords.Length; i++)
            {
                if (name.IndexOf(TargetRaceKeywords[i], StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            return false;
        }

        // Allows Silversol & DMS Synthetics to pass RJW loving/animation checks
        public static void AllowTargetMechPostfix(Pawn pawn, ref bool __result)
        {
            if (__result || pawn == null) return;
            if (IsTargetMech(pawn))
            {
                __result = true;
            }
        }

        // Automatically adds Bionic Vagina, Breasts, and Anus if missing
        public static void OnPawnSpawnSetup(Pawn __instance, Map map, bool respawningAfterLoad)
        {
            if (__instance == null || !IsTargetMech(__instance) || __instance.health?.hediffSet == null)
                return;

            try
            {
                EnsurePart(__instance, DefaultVaginaDefs, "Vagina", "Genitals");
                EnsurePart(__instance, DefaultBreastDefs, "Breasts", "Chest");
                EnsurePart(__instance, DefaultAnusDefs, "Anus", "Anus");
            }
            catch (Exception ex)
            {
                Log.Warning($"[SilversolRJWAnimBridge] Failed to add parts to {__instance.LabelShort}: {ex.Message}");
            }
        }

        private static void EnsurePart(Pawn pawn, string[] candidateDefNames, string matchKeyword, string preferredBodyPartKeyword)
        {
            // Skip if the pawn already has any matching RJW part hediff
            bool alreadyHas = pawn.health.hediffSet.hediffs.Any(h =>
                h?.def?.defName != null &&
                h.def.defName.IndexOf(matchKeyword, StringComparison.OrdinalIgnoreCase) >= 0);

            if (alreadyHas) return;

            // Find the first valid HediffDef from our preferred list
            HediffDef hediffDef = null;
            foreach (string defName in candidateDefNames)
            {
                hediffDef = DefDatabase<HediffDef>.GetNamedSilentFail(defName);
                if (hediffDef != null) break;
            }

            if (hediffDef == null) return;

            // Try to attach to the matching body part (Genitals / Chest / Anus), or null for whole-body fallback
            BodyPartRecord targetPart = pawn.RaceProps?.body?.AllParts?.FirstOrDefault(p =>
                p?.def?.defName != null &&
                p.def.defName.IndexOf(preferredBodyPartKeyword, StringComparison.OrdinalIgnoreCase) >= 0);

            pawn.health.AddHediff(hediffDef, targetPart);
        }
    }
}
