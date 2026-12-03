using System;
using System.Collections.Generic;

namespace Planeswalker.ForgeAot
{
    internal interface ISnapshotMemberSubscriber
    {
        void InvalidateMemberReads(bool escaped);
    }

    internal interface ISnapshotActivationSubscriber
    {
        void InvalidateActivatingPlayer();
    }

    internal sealed class SnapshotMemberWatch
    {
        private readonly List<(WeakReference<ISnapshotMemberSubscriber> Proof,int First,int Second,int[]? Other)> readers = new();
        private int nextSweep=4;
        private ISnapshotMemberSubscriber? staticSource;
        private HashSet<int>? staticSlots;

        internal void WatchStaticSource(ISnapshotMemberSubscriber source,int slot)
        {
            staticSource = source;
            (staticSlots ??= new HashSet<int>()).Add(slot);
        }

        internal void Add(WeakReference<ISnapshotMemberSubscriber> proof,List<int> slots)
        {
            if(slots.Count>2)slots.Sort();
            Add(proof,slots.Count==0?-1:slots[0],slots.Count<2?-1:slots[1],slots.Count>2?slots.ToArray():null);
        }

        internal void Add(WeakReference<ISnapshotMemberSubscriber> proof,int first,int second,int[]? all)
        {
            // Writes always visit the readers. Registration on an unchanged,
            // widely shared object only needs an occasional sweep of expired proofs.
            if(readers.Count>=nextSweep){
                readers.RemoveAll(entry=>!entry.Proof.TryGetTarget(out _));
                nextSweep=Math.Max(4,readers.Count*2);
            }
            readers.Add((proof,first,second,all));
        }

        internal void BeforeWrite(int slot, bool activator)
        {
            if (staticSlots?.Contains(slot) == true) staticSource!.InvalidateMemberReads(false);
            for (int i = readers.Count - 1; i >= 0; i--)
            {
                var entry = readers[i];
                if (!entry.Proof.TryGetTarget(out var proof))
                    readers.RemoveAt(i);
                else if (entry.First==slot||entry.Second==slot||entry.Other!=null&&Array.BinarySearch(entry.Other,slot)>=0)
                {
                    if (activator && proof is ISnapshotActivationSubscriber filtered)
                        filtered.InvalidateActivatingPlayer();
                    else
                        proof.InvalidateMemberReads(false);
                }
            }
        }

        internal void BeforeStorageChange(bool escaped)
        {
            staticSource?.InvalidateMemberReads(escaped);
            for (int i = readers.Count - 1; i >= 0; i--)
            {
                if (!readers[i].Proof.TryGetTarget(out var proof))
                    readers.RemoveAt(i);
                else
                    proof.InvalidateMemberReads(escaped);
            }
        }
    }
}
