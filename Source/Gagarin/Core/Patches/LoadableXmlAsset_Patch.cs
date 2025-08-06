using HarmonyLib;
using RocketMan;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using Verse;
using static Mono.Security.X509.X520;

// This file primarily handles patching of the LoadableXmlAsset constructor.
// In particular, it patches the constructor ensuring both instnaces utilized correctly
// It does this to compute the hashes of the XML content being loaded, which is essential for caching and asset management.
// Additionally, it adds the filepath (id) to the HashSet<string> Context.assets 

// 1.5 -> 1.6
// LoadableXmlAsset constructor signature changed - two ctors now 
// needs to check both string-based & FileInfo-based constructors

namespace Gagarin
{
    public static class LoadableXmlAsset_Constructor_Patch
    {
        [Main.OnInitialization]
        public static void Start()
        { 

            // 1. check which constructor is used
            var ctor_string = AccessTools.Constructor(typeof(LoadableXmlAsset), new[] { typeof(string), typeof(string) });

            if (ctor_string != null)
            {
                Finder.Harmony.Patch(ctor_string,
                    postfix: new HarmonyMethod(AccessTools.Method(typeof(LoadableXmlAsset_Constructor_Patch), nameof(PostfixString))));
            }

            var ctor_fileInfo = AccessTools.Constructor(typeof(LoadableXmlAsset), new[] { typeof(FileInfo), typeof(ModContentPack) });

            if (ctor_fileInfo != null)
            {
                Finder.Harmony.Patch(ctor_fileInfo, 
                    postfix: new HarmonyMethod(AccessTools.Method(typeof(LoadableXmlAsset_Constructor_Patch), nameof(PostfixFile))));

            }
        }

        // 2. patch constructor by param
        public static void PostfixString(LoadableXmlAsset __instance, string text)
        {
            // Log.Message($"GAGARIN: LoadableXmlAsset_Constructor_Patch.PostfixString: {__instance.name} in {__instance.fullFolderPath}");
            // Log.Message($"GAGARIN: LoadableXmlAsset_Constructor_Patch.PostfixString: {text}");
            Process(__instance, text);
        }

        public static void PostfixFile(LoadableXmlAsset __instance, FileInfo file, ModContentPack mod) 
        {
            // Log.Message($"GAGARIN: LoadableXmlAsset_Constructor_Patch.PostfixFile: {__instance.name} in {__instance.fullFolderPath}");
            string contents = __instance.xmlDoc.OuterXml;
            Process(__instance, contents);
        }

        // 3. Process contents via helper
        private static void Process(LoadableXmlAsset __instance, string contents)
        {
            if (Context.IsLoadingModXML || Context.IsLoadingPatchXML)
            {
                try
                {
                    string current    = AssetHashingUtility.CalculateHashMd5(contents);
                    UInt64 currentInt = AssetHashingUtility.CalculateHash(contents);
                    string id         = __instance.GetLoadableId(); // full filepath

                    lock (Context.AssetsHashes)
                    {
                        if (!Context.AssetsHashes.TryGetValue(id, out string old) || !Context.AssetsHashesInt.TryGetValue(id, out ulong oldInt) || current != old || oldInt != currentInt)
                        {
                            try
                            {
                                if (GagarinEnvironmentInfo.CacheExists && Context.IsUsingCache)
                                {
                                    string message = Context.IsLoadingPatchXML ? "Patches changed!" : "Asset changed!";

                                    Log.Warning($"GAGARIN: {message}" +
                                        $"<color=red>{__instance.name}</color>:<color=red>{Context.CurrentLoadingMod?.PackageId ?? "Unknown"}</color> " +
                                        $"in {__instance.fullFolderPath}");
                                }
                            }
                            finally
                            {
                                Context.IsUsingCache = false;
                            }                            
                        }
                        Context.Assets.Add(id);
                        Context.AssetsHashes[id] = current;
                        Context.AssetsHashesInt[id] = (ulong)currentInt;
                    }
                }
                catch (Exception er)
                {
                    Context.IsUsingCache = false;
                    Logger.Debug("GAGARIN: Failed in LoadableXmlAsset", exception: er);
                }
            }
        }
    }
}
