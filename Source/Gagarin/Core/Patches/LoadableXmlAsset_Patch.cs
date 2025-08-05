using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Diagnostics;
using HarmonyLib;
using RocketMan;
using Verse;

// 1.5 -> 1.6 
// LoadableXmlAsset constructor signature changed - two ctors now 
// needs to check both string-based & FileInfo-based constructors
// 

namespace Gagarin
{
    public static class LoadableXmlAsset_Constructor_Patch
    {
        [Main.OnInitialization]
        public static void Start()
        { 
            // 1. check which constructor is used
            var ctor_string = AccessTools.Constructor(typeof(LoadableXmlAsset), new[] { typeof(string), typeof(string) });
            var postfixString = AccessTools.Method(typeof(LoadableXmlAsset_Constructor_Patch), nameof(PostfixString));
            ;
            if (ctor_string != null && postfixString != null)
            {
                
                Finder.Harmony.Patch(ctor_string, postfix: new HarmonyMethod(postfixString));
            }

            var ctor_fileInfo = AccessTools.Constructor(typeof(LoadableXmlAsset), new[] { typeof(FileInfo), typeof(ModContentPack) });
            var postfixFile = AccessTools.Method(typeof(LoadableXmlAsset_Constructor_Patch), nameof(PostfixFile));

            if (ctor_fileInfo != null && postfixFile != null)
            {
                Finder.Harmony.Patch(ctor_fileInfo, postfix: new HarmonyMethod(postfixFile));
            }
        }

        // 2. patch constructor by param
        public static void PostfixString(LoadableXmlAsset __instance, string text)
        {
            Process(__instance, text);
        }

        public static void PostfixFile(LoadableXmlAsset __instance, FileInfo file, ModContentPack mod) 
        {
            string text = File.ReadAllText(file.FullName);   
            Process(__instance, text);
        }

        // 3. Process contents - original method converted to helper
        // Smoke crack and it works
        private static void Process(LoadableXmlAsset __instance, string contents)
        {
            if (Context.IsLoadingModXML || Context.IsLoadingPatchXML)
            {
                try
                {
                    string current    = AssetHashingUtility.CalculateHashMd5(contents);
                    UInt64 currentInt = AssetHashingUtility.CalculateHash(contents);
                    string id         = __instance.GetLoadableId();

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
