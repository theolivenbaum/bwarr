using System;
using System.Collections;
using System.Collections.Generic;

namespace BWArr;

public partial class BWArr<T> : IEnumerable<T>
{
    internal List<Segment<T>?> WhiteSegments;
    private int _total;
    private readonly IComparer<T> _comparer;

    public int Count => GetCount();

    public BWArr(IComparer<T>? comparer = null, int capacity = 0)
    {
        _comparer = comparer ?? Comparer<T>.Default;
        _total = 0;

        int wSegNum = Segment<T>.CalculateWhiteSegmentsQuantity(capacity);
        WhiteSegments = new List<Segment<T>?>(wSegNum);
        for (int i = 0; i < wSegNum; i++)
        {
            WhiteSegments.Add(null);
        }
    }

    public BWArr(IEnumerable<T> collection, IComparer<T>? comparer = null) : this(comparer)
    {
        if (collection == null) throw new ArgumentNullException(nameof(collection));

        var slice = new List<T>(collection);
        int l = slice.Count;
        if (l == 0) return;

        int copyFrom = 0;
        int wSegNum = Segment<T>.CalculateWhiteSegmentsQuantity(l);

        // Ensure capacity
        if (WhiteSegments.Capacity < wSegNum)
        {
            WhiteSegments.Capacity = wSegNum;
        }
        while (WhiteSegments.Count < wSegNum)
        {
            WhiteSegments.Add(null);
        }

        int rank = 0;

        while (l > 0)
        {
            int mask = 1 << rank;
            if ((mask & l) == 0)
            {
                rank++;
                continue;
            }

            var seg = new Segment<T>(rank);
            // Ensure segregation is valid
            if (rank >= WhiteSegments.Count)
            {
                 // Should not happen if wSegNum is correct
                 while (WhiteSegments.Count <= rank) WhiteSegments.Add(null);
            }

            slice.CopyTo(copyFrom, seg.Elements, 0, mask);

            // Sort elements
            Array.Sort(seg.Elements, _comparer);

            WhiteSegments[rank] = seg;

            copyFrom += mask;
            l -= mask;
            rank++;
        }
        _total = slice.Count;
    }

    public void Insert(T element)
    {
        // bwa.total + 1
        int destSegSize = (_total + 1) & -(_total + 1);
        int destSegRank = Segment<T>.TrailingZeros(destSegSize);
        EnsureSeg(destSegRank);

        var destSeg = WhiteSegments[destSegRank]!;
        destSeg.Elements[destSegSize - 1] = element;

        int destReadPtr = destSegSize - 1;
        for (int segmentNumber = 0; segmentNumber < destSegRank; segmentNumber++)
        {
            // We assume lower segments exist if we are merging up?
            // Actually, inactive segments might be null if Compact was called?
            // But Insert logic relies on merging from lower segments that just became full?
            // Wait. "Merge segments" logic in Go.
            // Insert:
            // destSegRank is the target segment rank.
            // We iterate 0 to destSegRank-1.
            // These segments must be active and full?
            // If total=1 (binary 1). Insert. total+1=2 (binary 10). destSegSize=2. destSegRank=1.
            // loop segmentNumber 0.
            // merge seg 0 into seg 1.
            // Seg 0 must exist.
            // Since total had bit 0 set, Seg 0 must be non-null.

            var sourceSeg = WhiteSegments[segmentNumber];
            if (sourceSeg == null)
            {
                // This implies internal inconsistency if bit was set?
                // Or maybe bit was not set?
                // If total=1. Bit 0 is 1. Seg 0 is active.
                // Insert merges Seg 0 into Seg 1.
                // So Seg 0 must be present.
                // If Seg 0 is null, something is wrong.
                throw new InvalidOperationException($"Segment {segmentNumber} is null during Insert, but expected to be merged.");
            }

            Segment<T>.MergeSegments(sourceSeg, destSeg, _comparer, destReadPtr);
            destReadPtr -= 1 << segmentNumber;
        }
        _total++;
    }

    public bool ReplaceOrInsert(T element, out T old)
    {
        old = default!;
        int seg, ind;
        Search(element, out seg, out ind);
        if (ind < 0)
        {
            Insert(element);
            return false;
        }
        old = WhiteSegments[seg]!.Elements[ind];
        WhiteSegments[seg]!.Elements[ind] = element;
        return true;
    }

    public bool Has(T element)
    {
        int seg, ind;
        Search(element, out seg, out ind);
        return ind >= 0;
    }

    public bool TryGetValue(T element, out T res)
    {
        res = default!;
        int segNum, index;
        Search(element, out segNum, out index);
        if (index >= 0)
        {
            res = WhiteSegments[segNum]!.Elements[index];
            return true;
        }
        return false;
    }

    public bool TryRemove(T element, out T deleted)
    {
        deleted = default!;
        int segNum, index;
        Search(element, out segNum, out index);
        if (segNum < 0)
        {
            return false;
        }
        deleted = Del(segNum, index);
        return true;
    }

    public bool TryRemoveMax(out T deleted)
    {
        deleted = default!;
        if (_total == 0)
        {
            return false;
        }
        int seg, ind;
        MaxInternal(out seg, out ind);
        deleted = Del(seg, ind);
        return true;
    }

    public bool TryRemoveMin(out T deleted)
    {
        deleted = default!;
        if (_total == 0)
        {
            return false;
        }
        int seg, ind;
        MinInternal(out seg, out ind);
        deleted = Del(seg, ind);
        return true;
    }

    private int GetCount()
    {
        int deleted = 0;
        for (int i = 0; i < WhiteSegments.Count; i++)
        {
            if ((_total & (1 << i)) != 0)
            {
                var seg = WhiteSegments[i];
                if (seg != null)
                {
                    deleted += seg.DeletedNum;
                }
            }
        }
        return _total - deleted;
    }

    public bool Max(out T maxElem)
    {
        maxElem = default!;
        if (_total == 0)
        {
            return false;
        }
        int seg, ind;
        MaxInternal(out seg, out ind);
        maxElem = WhiteSegments[seg]!.Elements[ind];
        return true;
    }

    public bool Min(out T minElem)
    {
        minElem = default!;
        if (_total == 0)
        {
            return false;
        }
        int seg, ind;
        MinInternal(out seg, out ind);
        minElem = WhiteSegments[seg]!.Elements[ind];
        return true;
    }

    public void Clear(bool dropSegments = false)
    {
        _total = 0;
        if (dropSegments)
        {
            WhiteSegments.Clear();
        }
    }

    public BWArr<T> Clone()
    {
        var newBWA = new BWArr<T>(_comparer)
        {
            _total = _total,
            WhiteSegments = new List<Segment<T>?>(WhiteSegments.Count)
        };

        for (int i = 0; i < WhiteSegments.Count; i++)
        {
            if ((_total & (1 << i)) != 0 && WhiteSegments[i] != null)
            {
                newBWA.WhiteSegments.Add(WhiteSegments[i]!.DeepCopy());
            }
            else
            {
                 newBWA.WhiteSegments.Add(null);
            }
        }
        return newBWA;
    }

    public void Compact()
    {
        for (int i = 0; i < WhiteSegments.Count; i++)
        {
             if ((_total & (1 << i)) == 0)
             {
                 WhiteSegments[i] = null;
             }
        }
    }

    // Internal helpers

    private T Del(int segNum, int index)
    {
        var seg = WhiteSegments[segNum]!;
        T deleted = seg.Elements[index];
        seg.Deleted[index] = true;
        seg.DeletedNum++;

        if (index == seg.MinNonDeletedIdx)
        {
            seg.MinNonDeletedIdx++;
        }
        if (index == seg.MaxNonDeletedIdx)
        {
            seg.MaxNonDeletedIdx--;
        }

        int segmentCapacity = 1 << segNum;
        int halfSegmentCapacity = segmentCapacity >> 1;

        if (seg.DeletedNum < halfSegmentCapacity)
        {
            return deleted;
        }

        if (segNum == 0)
        {
            _total--;
            seg.DeletedNum = 0;
            seg.MinNonDeletedIdx = 0;
            seg.MaxNonDeletedIdx = seg.Elements.Length - 1;
            seg.Deleted[0] = false;
            return deleted;
        }

        if ((halfSegmentCapacity & _total) == 0)
        {
            EnsureSeg(segNum - 1);
            Segment<T>.DemoteSegment(seg, WhiteSegments[segNum - 1]!);
        }
        else
        {
            Segment<T>.MoveNonDeletedValuesToSegmentEnd(seg);
            Segment<T>.MergeSegmentsForDel(WhiteSegments[segNum - 1]!, seg, _comparer, halfSegmentCapacity);
            seg.DeletedNum = WhiteSegments[segNum - 1]!.DeletedNum;
        }
        _total -= halfSegmentCapacity;
        return deleted;
    }

    private void MinInternal(out int segNum, out int index)
    {
        segNum = 0;
        // First, skip non-used segments:
        for (int i = 0; i < WhiteSegments.Count; i++)
        {
            if ((_total & (1 << i)) != 0)
            {
                segNum = i;
                break;
            }
        }

        index = WhiteSegments[segNum]!.Min(_comparer);

        for (int seg = segNum + 1; seg < WhiteSegments.Count; seg++)
        {
            if ((_total & (1 << seg)) == 0)
            {
                continue;
            }
            // Check null? It should be not null if bit is set.
            var s = WhiteSegments[seg];
            if (s == null) continue; // Should not happen

            int ind = s.Min(_comparer);
            if (_comparer.Compare(s.Elements[ind], WhiteSegments[segNum]!.Elements[index]) <= 0)
            {
                segNum = seg;
                index = ind;
            }
        }
    }

    private void MaxInternal(out int segNum, out int index)
    {
        segNum = 0;
        for (int i = 0; i < WhiteSegments.Count; i++)
        {
            if ((_total & (1 << i)) != 0)
            {
                segNum = i;
                break;
            }
        }

        index = WhiteSegments[segNum]!.MaxNonDeletedIndex();

        for (int seg = segNum + 1; seg < WhiteSegments.Count; seg++)
        {
             if ((_total & (1 << seg)) == 0)
            {
                continue;
            }
            var s = WhiteSegments[seg];
            if (s == null) continue;

            int ind = s.MaxNonDeletedIndex();
            if (_comparer.Compare(s.Elements[ind], WhiteSegments[segNum]!.Elements[index]) >= 0)
            {
                segNum = seg;
                index = ind;
            }
        }
    }

    private void Search(T element, out int segNum, out int index)
    {
        for (segNum = WhiteSegments.Count - 1; segNum >= 0; segNum--)
        {
            if ((_total & (1 << segNum)) == 0)
            {
                continue;
            }
            var seg = WhiteSegments[segNum];
            if (seg == null) continue;

            if ((index = seg.FindRightmostNotDeleted(_comparer, element)) >= 0)
            {
                return;
            }
        }
        segNum = -1;
        index = -1;
    }

    private void EnsureSeg(int rank)
    {
        int l = WhiteSegments.Count;
        if (rank >= l)
        {
             // Add missing segments
             for (int i = l; i <= rank; i++)
             {
                 WhiteSegments.Add(null);
             }
        }

        if (WhiteSegments[rank] == null)
        {
            WhiteSegments[rank] = new Segment<T>(rank);
        }
    }


    public IEnumerable<T> UnorderedWalk()
    {
        for (int i = 0; i < WhiteSegments.Count; i++)
        {
            if ((_total & (1 << i)) == 0)
            {
                continue;
            }
            var seg = WhiteSegments[i];
            if (seg == null) continue;

            for (int j = 0; j < seg.Elements.Length; j++)
            {
                if (seg.Deleted[j])
                {
                    continue;
                }
                yield return seg.Elements[j];
            }
        }
    }
}
