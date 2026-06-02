using System.Reflection;
using System.Reflection.Emit;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.NET.Common;
using BepInExResoniteShim;
using FrooxEngine;
using FrooxEngine.ProtoFlux;
using HarmonyLib;

namespace WikiRemover;

[ResonitePlugin(PluginMetadata.GUID, PluginMetadata.NAME, PluginMetadata.VERSION, PluginMetadata.AUTHORS, PluginMetadata.REPOSITORY_URL)]
[BepInDependency(BepInExResoniteShim.PluginMetadata.GUID, BepInDependency.DependencyFlags.HardDependency)]
public class Plugin : BasePlugin
{
#nullable disable
    internal static new ManualLogSource Log;
    public static ConfigEntry<bool> showComponent;
    public static ConfigEntry<bool> showProtoflux;
#nullable enable

    public override void Load()
    {
        Log = base.Log;
        
        showComponent = Config.Bind("General", "ShowComponent", false, "Whether to show wiki button on components");
        showProtoflux = Config.Bind("General", "ShowProtoflux", false, "Whether to show wiki button on protoflux tool");
        
        HarmonyInstance.PatchAll();
    }

    private static MethodInfo wikiFunc = AccessTools.Method(typeof(Hyperlink), nameof(Hyperlink.AttachForWikiPage));

    [HarmonyPatch(typeof(ProtoFluxTool), nameof(ProtoFluxTool.GenerateMenuItems))]
    public static class ProtofluxPatch
    {
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> codes)
        {
            var found = false;
            foreach (var code in codes)
            {
                if (code.Calls(wikiFunc))
                {
                    found = true;
                    yield return new(OpCodes.Call, ((Delegate)FakeWikiFunc).Method);
                }
                else
                {
                    yield return code;
                }
            }

            if (!found)
            {
                Log.LogError("Failed to patch ProtofluxPatch");
            }
        }

        public static Hyperlink? FakeWikiFunc(Slot slot, Type type)
        {
            if(showProtoflux.Value) return Hyperlink.AttachForWikiPage(slot, type);
            slot.Destroy();
            return null;
        }
    }

    [HarmonyPatch(typeof(WorkerInspector), "BuildUIForComponent")]
    public static class ComponentPatch
    {
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> codes)
        {
            var found = false;
            foreach (var code in codes)
            {
                if (code.Calls(wikiFunc))
                {
                    found = true;
                    yield return new(OpCodes.Call, ((Delegate)FakeWikiFunc).Method);
                }
                else
                {
                    yield return code;
                }
            }

            if (!found)
            {
                Log.LogError("Failed to patch ProtofluxPatch");
            }
        }

        public static Hyperlink? FakeWikiFunc(Slot slot, Type type)
        {
            if(showComponent.Value) return Hyperlink.AttachForWikiPage(slot, type);
            slot.Destroy();
            return null;
        }
    }
}
