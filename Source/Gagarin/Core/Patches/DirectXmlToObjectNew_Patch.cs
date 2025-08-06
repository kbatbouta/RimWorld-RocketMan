using System;
using System.Xml;
using RocketMan;
using Verse;

// So 1.5 -> 1.6 updated LoadedModManager.ParseAndProcessXML() to use DirectXmlToObjectNew.DefFromNodeNew()
// instead of DirectXmlLoader.DefFromNode. This patch is for the new method,
// See DirectXmlLoader_Patch.cs for the old method patch - method signature is the same, its just a matter of postfixing the correct method.
// If I had to guess this'll probably need to be updated again in the future once they inevitably rename the method again, so ill keep this doc here for reference. 

namespace Gagarin
{
	public static class DirectXmlToObjectNew_Patch
    {
        [GagarinPatch(typeof(DirectXmlToObjectNew), nameof(DirectXmlToObjectNew.DefFromNodeNew))]
        public static class DirectXmlToObjectNew_DefFromNodeNew_Patch
		{
            public static void Postfix(XmlNode node, LoadableXmlAsset loadingAsset, Def __result)
            {
                Log.Message($"GAGARIN: DirectXmlToObjectNew_DefFromNodeNew_Patch.Postfix:");
                if (!Context.IsUsingCache && __result != null)
                {
                    try
                    {
                        Logger.Message($"GAGARIN: Succeded in LoadableXmlAsset: {__result?.defName}");
                        CachedDefHelper.Register(__result, node, loadingAsset);
                    }
                    catch (Exception er)
                    {
                        Logger.Debug("GAGARIN: Failed in LoadableXmlAsset", exception: er);
                        Context.IsUsingCache = false;
                    }
                }
            }
		}
	}
}

