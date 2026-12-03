using System;
using System.Linq;
using System.Collections.Generic;
namespace Planeswalker.ForgeAot
{
    public sealed partial class JRuntime
    {
        private int inlineDepth;
        private readonly Dictionary<(string,string,string,string),InlineEntry> inlineEntries=new();
        private readonly InlineEntry?[] recentInlineEntries=new InlineEntry?[512];
        private sealed class InlineEntry
        {
            internal readonly JMethod Method;
            internal readonly (string Owner,string Name,string Descriptor,string Kind) Key;
            internal readonly bool Instance,Virtual;
            internal string? Dispatch,ReturnType;
            internal int LinkVersion;
            internal JField? Getter;
            internal JFrame? SpareFrame;

            internal InlineEntry(JMethod method,(string Owner,string Name,string Descriptor,string Kind) key)
            {
                Method=method;Key=key;
                Virtual=key.Kind=="invokevirtual"||key.Kind=="invokeinterface";
                Instance=Virtual||key.Kind=="invokespecial";
            }
        }
        public bool CanPauseForInput => inlineDepth == 0;
        public int SynchronousInstructionLimit {get;set;}=1000000;
        // equals/compareTo are synchronous Java contracts. Execute their original generated
        // methods in a bounded nested frame scope. The outer frame must never be stepped or
        // unwound by this scope, and user interaction inside these callbacks is unsupported.
        public JValue InvokeSynchronous(string owner,string name,string descriptor,JValue receiver,JValue[] arguments,string kind="invokevirtual")=>InlineCall(owner,name,descriptor,receiver,arguments,kind);
        public JValue InvokeSynchronousWithBudget(string owner,string name,string descriptor,JValue receiver,JValue[] arguments,int instructionBudget,string kind="invokevirtual")=>InlineCall(owner,name,descriptor,receiver,arguments,kind,instructionBudget);
        private JValue InlineCall(string owner,string name,string descriptor,JValue receiver,JValue[] arguments,string kind="invokevirtual",int? callBudget=null)
        {
            if(inlineDepth>=128)throw Fault("java/lang/StackOverflowError");
            var key=(owner,name,descriptor,kind);
            int site=System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(name)&(recentInlineEntries.Length-1);
            var entry=recentInlineEntries[site];
            if(entry==null||!ReferenceEquals(entry.Key.Name,name)||!ReferenceEquals(entry.Key.Owner,owner)||
               !ReferenceEquals(entry.Key.Descriptor,descriptor)||!ReferenceEquals(entry.Key.Kind,kind)){
              if(!inlineEntries.TryGetValue(key,out entry)){
                string returns=descriptor.Substring(descriptor.IndexOf(')')+1);
                var method=new JMethod(-106,"java/lang/Object","<native-synchronous-callback>","()"+returns,8,0,arguments.Length+2,Array.Empty<JHandler>(),(r,f)=>
                {if(!r.Tick())return JStep.Yield;if(f.Pc==1)return returns=="V"?JStep.ReturnVoid:JStep.Return(f.Pop());return r.Call(f,owner,name,descriptor,kind,1);});
                entry=new InlineEntry(method,key);
                inlineEntries.Add(key,entry);
              }
              recentInlineEntries[site]=entry;
            }
            int budget=callBudget??SynchronousInstructionLimit;
            if(arguments.Length==0&&budget>=5&&TryInlineGetter(entry,key,receiver,out var direct))return direct;

            int boundary=frames.Count,savedInstructions=instructions;var savedState=State;var savedResult=Result;int used=0;
            var entryFrame=entry.SpareFrame??new JFrame(entry.Method,default,Array.Empty<JValue>());
            entry.SpareFrame=null;
            // A callback can recurse or expose its frame to class initialization
            // and diagnostics. They mark exposed frames with the usual -1 sentinel.
            entryFrame.PoolSlot=CanReuseCallFrames?-2:-1;
            if(kind!="invokestatic")entryFrame.Push(receiver);
            foreach(var value in arguments)entryFrame.Push(value);
            entryFrame.Pc=2;
            frames.Add(entryFrame);inlineDepth++;
            try
            {
                State=JRunState.Running;
                if(budget<=0)throw new ArgumentOutOfRangeException(nameof(SynchronousInstructionLimit));
                var state=RunScoped(budget,boundary);used=budget-instructions;
                if(state==JRunState.Waiting)throw new PortGap("Synchronous Java callback attempted host interaction: "+owner+"."+name);
                if(frames.Count!=boundary){Trace?.Invoke("INSTRUCTION LIMIT\nJAVA STACK\n"+string.Join("\n",frames.AsEnumerable().Reverse().Select(f=>f.Method.Key+" pc="+f.LastPc)));throw new PortGap("Synchronous Java callback exceeded instruction limit: "+owner+"."+name);}
                if(entryFrame.PoolSlot==-2&&CanReuseCallFrames&&entry.SpareFrame==null&&entryFrame.ResetForPool(MaxPooledFrameSlots))
                    entry.SpareFrame=entryFrame;
                return Result;
            }
            finally{inlineDepth--;instructions=savedInstructions-used;State=savedState;Result=savedResult;}
        }
        private bool TryInlineGetter(InlineEntry entry,(string Owner,string Name,string Descriptor,string Kind) key,JValue receiver,out JValue result)
        {
            result=default;
            if(!entry.Instance||!CacheLinkedMembers||CollectCoverage||Trace!=null||MethodEntered!=null||MethodReturned!=null||Pending!=null||
               receiver.Reference is not JObject target||target.HostStorage)return false;

            CheckLinkCaches();
            string dispatch=entry.Virtual?target.ClassName:key.Owner;
            if(!ReferenceEquals(entry.Dispatch,dispatch)||entry.LinkVersion!=linkVersion)
            {
                // A cold or invalidated link follows the normal VM path, including
                // whatever Java failure or native binding that path establishes.
                if(!callLinks.TryGetValue((key.Owner,key.Name,key.Descriptor,key.Kind,dispatch),out var link))return false;
                entry.Getter=link.Binding==null?link.Method?.DirectInstanceField:null;
                entry.ReturnType=link.Method?.ReturnType;
                entry.Dispatch=dispatch;
                entry.LinkVersion=linkVersion;
            }
            if(entry.Getter is not JField field||!TryGetInstanceField(target,field,out var value))return false;

            // Two synthetic callback ticks plus the three verified getter opcodes.
            // Synchronous scopes already suppress wall-clock slicing.
            instructions-=5;
            result=JNumbers.Narrow(entry.ReturnType!,value);
            return true;
        }
        private void InlineVoid(string owner,string name,string descriptor,JValue receiver,JValue[] arguments)=>InlineCall(owner,name,descriptor,receiver,arguments);
    }
}
