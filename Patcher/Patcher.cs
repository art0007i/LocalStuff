using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using BepInEx.Preloader.Core.Patching;
using HarmonyLib;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Mono.Cecil.Rocks;
using MonoMod.Utils;
using MethodAttributes = Mono.Cecil.MethodAttributes;
using ParameterAttributes = Mono.Cecil.ParameterAttributes;

namespace LocalStuff;

[PatcherPluginInfo(GUID, Name, Version)]
public class Patcher : BasePatcher
{
    public const string GUID = "art0007i.LocalStuff";
    public const string Name = "Local Stuff";
    public const string Version = "1.1.0";


    [TargetAssembly("FrooxEngine.dll")]
    [Experimental("SYSLIB5007")]
    public bool PatchEntityHelper(ref AssemblyDefinition assembly, string filename)
    {
        Log.LogInfo("The patcher the running");
        var entityHelper = assembly.MainModule.GetType("FrooxEngine.EntityHelper");
        var slot = assembly.MainModule.GetType("FrooxEngine.Slot");
        var SKYFROSTASSEMBLYref = assembly.MainModule.AssemblyReferences.Single(x => x.Name == "SkyFrost.Base.Models");
        var SKYFROSTASSEMBLY =
            assembly.MainModule.AssemblyResolver.Resolve(SKYFROSTASSEMBLYref);
        var favoriteEntity = assembly.MainModule.ImportReference(SKYFROSTASSEMBLY.MainModule.GetType("SkyFrost.Base.FavoriteEntity"));

        var methodToPatch = entityHelper.Methods.Single(x => x.Name == "SpawnEntity" && x.GenericParameters.Count == 1);
        var genParam = methodToPatch.GenericParameters.First();

        var funcSlotI = assembly.MainModule.ImportReference(typeof(System.Func<,>))
            .MakeGenericInstanceType(slot, genParam);
        
        //Method : LocalStuff_SpawnEntityPatch
        var md_LocalStuff_SpawnEntityPatch_3 = new MethodDefinition("LocalStuff_SpawnEntityPatch",
            MethodAttributes.Static | MethodAttributes.Private | MethodAttributes.HideBySig,
            assembly.MainModule.ImportReference(typeof(System.Threading.Tasks.Task<>))
                .MakeGenericInstanceType(assembly.MainModule.TypeSystem.Object));
        entityHelper.Methods.Add(md_LocalStuff_SpawnEntityPatch_3);
        md_LocalStuff_SpawnEntityPatch_3.Body.InitLocals = true;

        //Parameters of 'async Task<object> LocalStuff_SpawnEntityPatch(Slot slot, FavoriteEntity favorite, Delegate fallback, Type type) {...'
        var p_type_1 = new ParameterDefinition("slot", ParameterAttributes.None, slot);
        var p_type_2 = new ParameterDefinition("favorite", ParameterAttributes.None, favoriteEntity);
        var p_type_3 = new ParameterDefinition("fallback", ParameterAttributes.None,
            assembly.MainModule.ImportReference(typeof(System.Delegate)));
        var p_type_4 = new ParameterDefinition("type", ParameterAttributes.None,
            assembly.MainModule.ImportReference(typeof(System.Type)));
        md_LocalStuff_SpawnEntityPatch_3.Parameters.AddRange([
            p_type_1, p_type_2, p_type_3, p_type_4
        ]);
        var il_LocalStuff_SpawnEntityPatch_4 = md_LocalStuff_SpawnEntityPatch_3.Body.GetILProcessor();

        //return Task.FromResult<object>(null);
        il_LocalStuff_SpawnEntityPatch_4.Emit(OpCodes.Ldnull);
        var mr_FromResult_6 = new MethodReference("FromResult", assembly.MainModule.TypeSystem.Void, assembly.MainModule.ImportReference(typeof(System.Threading.Tasks.Task)))
        {
            HasThis = false,
            ExplicitThis = false,
            CallingConvention = 0,
        };
        var gi_TResult_7 = new GenericParameter("TResult", mr_FromResult_6);
        mr_FromResult_6.GenericParameters.Add(gi_TResult_7);
        mr_FromResult_6.ReturnType = assembly.MainModule.ImportReference(typeof(System.Threading.Tasks.Task<>)).MakeGenericInstanceType(gi_TResult_7);
        var p_result_8 = new ParameterDefinition("result", ParameterAttributes.None, gi_TResult_7);
        mr_FromResult_6.Parameters.Add(p_result_8);
        var gi_FromResult_9 = new GenericInstanceMethod(mr_FromResult_6);
        gi_FromResult_9.GenericArguments.Add(assembly.MainModule.TypeSystem.Object);
        il_LocalStuff_SpawnEntityPatch_4.Emit(OpCodes.Call, gi_FromResult_9);
        il_LocalStuff_SpawnEntityPatch_4.Emit(OpCodes.Ret);
        
        var mr_LocalStuff_SpawnEntityPatch_10 = new MethodReference(md_LocalStuff_SpawnEntityPatch_3.Name, md_LocalStuff_SpawnEntityPatch_3.ReturnType) {  HasThis = md_LocalStuff_SpawnEntityPatch_3.HasThis, ExplicitThis = md_LocalStuff_SpawnEntityPatch_3.ExplicitThis, DeclaringType = entityHelper, CallingConvention = md_LocalStuff_SpawnEntityPatch_3.CallingConvention,};
        foreach(var p in md_LocalStuff_SpawnEntityPatch_3.Parameters)
        {
            mr_LocalStuff_SpawnEntityPatch_10.Parameters.Add(new ParameterDefinition(p.Name, p.Attributes, p.ParameterType));
        }
        
        // AsyncHelpers.Await<T>
        var mr_Await_6 = new MethodReference(nameof(AsyncHelpers.Await), assembly.MainModule.TypeSystem.Void, assembly.MainModule.ImportReference(typeof(AsyncHelpers)))
        {
            HasThis = false,
            ExplicitThis = false,
            CallingConvention = 0,
        };
        var gi_T_8 = new GenericParameter("T", mr_Await_6);
        mr_Await_6.GenericParameters.Add(gi_T_8);
        mr_Await_6.ReturnType = gi_T_8;
        var p_result_9 = new ParameterDefinition("result", ParameterAttributes.None, assembly.MainModule.ImportReference(typeof(System.Threading.Tasks.Task<>)).MakeGenericInstanceType(gi_T_8));
        mr_Await_6.Parameters.Add(p_result_9);
        var gi_Await_9 = new GenericInstanceMethod(mr_Await_6);
        gi_Await_9.GenericArguments.Add(assembly.MainModule.TypeSystem.Object);
        
        var jumpToMe = Instruction.Create(OpCodes.Pop);
        methodToPatch.Body.Instructions.InsertRange(0,
        [
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Ldarg_2),
            Instruction.Create(OpCodes.Ldtoken, genParam),
            Instruction.Create(OpCodes.Call, assembly.MainModule.ImportReference(AccessTools.Method(typeof(System.Type), "GetTypeFromHandle"))),
            Instruction.Create(OpCodes.Call, mr_LocalStuff_SpawnEntityPatch_10),
            Instruction.Create(OpCodes.Call, gi_Await_9),

            Instruction.Create(OpCodes.Dup),
            Instruction.Create(OpCodes.Brfalse, jumpToMe),
            
            Instruction.Create(OpCodes.Unbox_Any, genParam),
            Instruction.Create(OpCodes.Ret),
            
            jumpToMe
        ]);

        return true;
    }
}