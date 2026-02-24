using System;
using System.Collections.Generic;
using System.Numerics;

namespace BWArr;

internal class Segment<T>
{
    public T[] Elements;
    public bool[] Deleted;
    public int DeletedNum;
    public int MinNonDeletedIdx;
    public int MaxNonDeletedIdx;

    public Segment(int rank)
    {
        int length = 1 << rank;
        Elements = new T[length];
        Deleted = new bool[length];
        DeletedNum = 0;
        MinNonDeletedIdx = 0;
        MaxNonDeletedIdx = length - 1;
    }

    private Segment()
    {
        Elements = Array.Empty<T>();
        Deleted = Array.Empty<bool>();
    }

    public static Segment<T>[] CreateSegments(int fromRank, int toRank)
    {
        var segments = new Segment<T>[toRank - fromRank];
        for (int i = fromRank; i < toRank; i++)
        {
            segments[i - fromRank] = new Segment<T>(i);
        }
        return segments;
    }

    // Merge lowSeg and highSeg into highSeg using highSeg free space at the beginning.
    public static void MergeSegments(Segment<T> lowSeg, Segment<T> highSeg, IComparer<T> cmp, int highSegReadIdx)
    {
        int lowSegReadIdx = 0;
        int lowSegEnd = lowSeg.Elements.Length;
        int highSegWriteIdx = highSegReadIdx - lowSegEnd;
        int highSegEnd = highSegReadIdx + lowSegEnd;

        var lowElements = lowSeg.Elements.AsSpan();
        var lowDeleted = lowSeg.Deleted.AsSpan();
        var highElements = highSeg.Elements.AsSpan();
        var highDeleted = highSeg.Deleted.AsSpan();

        while (highSegReadIdx < highSegEnd && lowSegReadIdx < lowSegEnd)
        {
            int cmpResult = cmp.Compare(highElements[highSegReadIdx], lowElements[lowSegReadIdx]);
            if ((cmpResult < 0) || (cmpResult == 0 && !highDeleted[highSegReadIdx]))
            {
                highElements[highSegWriteIdx] = highElements[highSegReadIdx];
                highDeleted[highSegWriteIdx] = highDeleted[highSegReadIdx];
                highSegReadIdx++;
            }
            else
            {
                highElements[highSegWriteIdx] = lowElements[lowSegReadIdx];
                highDeleted[highSegWriteIdx] = lowDeleted[lowSegReadIdx];
                lowSegReadIdx++;
            }
            highSegWriteIdx++;
        }

        // Copy remaining elements (only one of the segments contains it):
        int highRemaining = highSegEnd - highSegReadIdx;
        if (highRemaining > 0)
        {
            highElements.Slice(highSegReadIdx, highRemaining).CopyTo(highElements.Slice(highSegWriteIdx));
            highDeleted.Slice(highSegReadIdx, highRemaining).CopyTo(highDeleted.Slice(highSegWriteIdx));
            highSegWriteIdx += highRemaining;
        }

        int lowRemaining = lowSegEnd - lowSegReadIdx;
        if (lowRemaining > 0)
        {
             lowElements.Slice(lowSegReadIdx, lowRemaining).CopyTo(highElements.Slice(highSegWriteIdx));
             lowDeleted.Slice(lowSegReadIdx, lowRemaining).CopyTo(highDeleted.Slice(highSegWriteIdx));
        }

        highSeg.MinNonDeletedIdx = 0;
        highSeg.MaxNonDeletedIdx = highSeg.Elements.Length - 1;
        highSeg.DeletedNum += lowSeg.DeletedNum;
    }

    // Merge lowSeg and highSeg into highSeg using highSeg free space at the beginning.
    // Preserve FIFO order for deleting. Maintain min/max non-deleted indexes.
    public static void MergeSegmentsForDel(Segment<T> lowSeg, Segment<T> highSeg, IComparer<T> cmp, int highSegReadIdx)
    {
        int lowSegReadIdx = 0;
        int lowSegEnd = lowSeg.Elements.Length;
        int highSegWriteIdx = highSegReadIdx - lowSegEnd;
        int highSegEnd = highSegReadIdx + lowSegEnd;

        var lowElements = lowSeg.Elements.AsSpan();
        var lowDeleted = lowSeg.Deleted.AsSpan();
        var highElements = highSeg.Elements.AsSpan();
        var highDeleted = highSeg.Deleted.AsSpan();

        while (highSegReadIdx < highSegEnd && lowSegReadIdx < lowSegEnd)
        {
            int cmpResult = cmp.Compare(highElements[highSegReadIdx], lowElements[lowSegReadIdx]);
            // if (cmpResult > 0) || (cmpResult == 0 && !lowSeg.deleted[lowSegReadIdx])
            if (cmpResult > 0 || (cmpResult == 0 && !lowDeleted[lowSegReadIdx]))
            {
                highElements[highSegWriteIdx] = lowElements[lowSegReadIdx];
                highDeleted[highSegWriteIdx] = lowDeleted[lowSegReadIdx];
                lowSegReadIdx++;
            }
            else
            {
                highElements[highSegWriteIdx] = highElements[highSegReadIdx];
                highDeleted[highSegWriteIdx] = highDeleted[highSegReadIdx];
                highSegReadIdx++;
            }
            if (!highDeleted[highSegWriteIdx])
            {
                highSeg.MaxNonDeletedIdx = Math.Max(highSeg.MaxNonDeletedIdx, highSegWriteIdx);
                highSeg.MinNonDeletedIdx = Math.Min(highSeg.MinNonDeletedIdx, highSegWriteIdx);
            }
            highSegWriteIdx++;
        }

        while (highSegReadIdx < highSegEnd)
        {
            highElements[highSegWriteIdx] = highElements[highSegReadIdx];
            highDeleted[highSegWriteIdx] = highDeleted[highSegReadIdx];
            if (!highDeleted[highSegWriteIdx])
            {
                highSeg.MaxNonDeletedIdx = Math.Max(highSeg.MaxNonDeletedIdx, highSegWriteIdx);
                highSeg.MinNonDeletedIdx = Math.Min(highSeg.MinNonDeletedIdx, highSegWriteIdx);
            }
            highSegWriteIdx++;
            highSegReadIdx++;
        }
        while (lowSegReadIdx < lowSegEnd)
        {
            highElements[highSegWriteIdx] = lowElements[lowSegReadIdx];
            highDeleted[highSegWriteIdx] = lowDeleted[lowSegReadIdx];
            if (!highDeleted[highSegWriteIdx])
            {
                highSeg.MaxNonDeletedIdx = Math.Max(highSeg.MaxNonDeletedIdx, highSegWriteIdx);
                highSeg.MinNonDeletedIdx = Math.Min(highSeg.MinNonDeletedIdx, highSegWriteIdx);
            }
            highSegWriteIdx++;
            lowSegReadIdx++;
        }

        highSeg.DeletedNum += lowSeg.DeletedNum;
    }

    public static void DemoteSegment(Segment<T> from, Segment<T> to)
    {
        int w = 0;
        for (int r = 0; r < from.Elements.Length; r++)
        {
            if (from.Deleted[r])
            {
                continue;
            }
            to.Elements[w] = from.Elements[r];
            to.Deleted[w] = false;
            w++;
        }
        to.DeletedNum = 0;
        to.MinNonDeletedIdx = 0;
        to.MaxNonDeletedIdx = to.Elements.Length - 1;
    }

    // moveNonDeletedValuesToSegmentEnd moves all non-deleted values to the end of the segment, preserving their order.
    // It is used when a half of the elements in the segment deleted, as preparation for merging with lower segment.
    public static void MoveNonDeletedValuesToSegmentEnd(Segment<T> seg)
    {
        int length = seg.Elements.Length;
        int writePointer = length - 1;
        int readPointer = length - 1;
        int halfLength = length >> 1;

        while (writePointer >= halfLength)
        {
            if (!seg.Deleted[readPointer])
            {
                seg.Elements[writePointer] = seg.Elements[readPointer];
                seg.Deleted[writePointer] = false;
                writePointer--;
            }
            readPointer--;
        }
        seg.DeletedNum = halfLength;
        seg.MinNonDeletedIdx = halfLength;
        seg.MaxNonDeletedIdx = length - 1;
    }

    // returns index of the rightmost element equal to val that is not deleted.
    public int FindRightmostNotDeleted(IComparer<T> cmp, T val)
    {
        int b = MinNonDeletedIdx;
        int e = MaxNonDeletedIdx + 1;
        var elems = Elements;
        var del = Deleted;

        while (b < e)
        {
            int m = (b + e) >> 1;
            int cmpRes = cmp.Compare(val, elems[m]);
            if (cmpRes < 0)
            {
                e = m;
            }
            else if (cmpRes > 0)
            {
                b = m + 1;
            }
            else
            {
                // elements are equal - follow invariant: deleted elements are to the right (higher index) of non-deleted ones.
                if (del[m])
                {
                    e = m;
                }
                else
                {
                    b = m + 1;
                }
            }
        }

        int idx = b;
        if (idx == 0)
        {
            return -1;
        }
        idx--;
        if (Deleted[idx])
        {
            return -1;
        }
        if (cmp.Compare(Elements[idx], val) != 0)
        {
            return -1;
        }
        return idx;
    }

    // returns minimum element index with respect to FIFO constraint: if we have
    // several equal minimum elements, returns the rightmost one.
    public int Min(IComparer<T> cmp)
    {
        int minIdx = MinNonDeletedIndex();
        int maxIdx = MaxNonDeletedIndex();

        // Go implementation note:
        // for i := minIdx + 1; i <= maxIdx; i++ {
		//   if s.deleted[i] { // deleted elements can appear only after non-deleted equal ones;
		// 	  return minIdx
		//   }
		//   if cmp(s.elements[i], s.elements[minIdx]) != 0 {
		// 	  return minIdx
		//   }
		//   minIdx = i
	    // }
        // The loop is correct because elements are sorted.

        for (int i = minIdx + 1; i <= maxIdx; i++)
        {
            if (Deleted[i])
            {
                return minIdx;
            }
            if (cmp.Compare(Elements[i], Elements[minIdx]) != 0)
            {
                return minIdx;
            }
            minIdx = i;
        }
        return minIdx;
    }

    // returns index of the first element that is greater or equal to val and is not deleted.
    // If all elements are less than val, returns -1.
    public int FindGTOE(IComparer<T> cmp, T val)
    {
        var elems = Elements;
        int b = MinNonDeletedIdx;
        int e = MaxNonDeletedIdx + 1;

        while (b < e)
        {
            int m = (b + e) >> 1;
            int cmpRes = cmp.Compare(val, elems[m]);
            if (cmpRes <= 0)
            {
                e = m;
            }
            else
            {
                b = m + 1;
            }
        }
        if (b > MaxNonDeletedIdx)
        {
            return -1;
        }
        return NextNonDeletedAfter(b - 1);
    }

    // returns index of the first element that is less than val and is not deleted.
    // If all elements are greater or equal to val, returns -1.
    public int FindLess(IComparer<T> cmp, T val)
    {
        var elems = Elements;
        int b = MinNonDeletedIdx - 1;
        int e = MaxNonDeletedIdx;

        while (b < e)
        {
            int m = (b + e) >> 1;
            // Go: m := (b+e)>>1 + 1. Wait, (b+e)>>1 + 1?
            // Go integer division truncates towards zero. (b+e) can be negative if b is -1?
            // MinNonDeletedIdx >= 0. So b >= -1.
            // If b=-1, e=0. m = (-1+0)/2 + 1 = 0 + 1 = 1.
            // If b=0, e=1. m = (0+1)/2 + 1 = 0 + 1 = 1.
            // Standard binary search for "last element less than val".

            m = ((b + e) >> 1) + 1;

            if (m >= elems.Length) // Safety check, though logic should prevent this
            {
                 // Should not happen if e is within bounds
            }

            int cmpRes = cmp.Compare(val, elems[m]);
            if (cmpRes > 0)
            {
                b = m;
            }
            else
            {
                e = m - 1;
            }
        }
        return PrevNonDeletedBefore(e + 1);
    }

    public int MinNonDeletedIndex()
    {
        for (int i = MinNonDeletedIdx; i < Deleted.Length; i++)
        {
            if (!Deleted[i])
            {
                MinNonDeletedIdx = i;
                return i;
            }
        }
        return -1;
    }

    public int MaxNonDeletedIndex()
    {
        for (int i = MaxNonDeletedIdx; i >= 0; i--)
        {
            if (!Deleted[i])
            {
                MaxNonDeletedIdx = i;
                return i;
            }
        }
        return -1;
    }

    public int NextNonDeletedAfter(int index)
    {
        int l = Deleted.Length;
        for (int i = index + 1; i < l; i++)
        {
            if (!Deleted[i])
            {
                return i;
            }
        }
        return l; // Return length if not found (Go returns l)
    }

    public int PrevNonDeletedBefore(int index)
    {
        for (int i = index - 1; i >= 0; i--)
        {
            if (!Deleted[i])
            {
                return i;
            }
        }
        return -1;
    }

    public Segment<T> DeepCopy()
    {
        var newSeg = new Segment<T>
        {
            Elements = (T[])Elements.Clone(),
            Deleted = (bool[])Deleted.Clone(),
            DeletedNum = DeletedNum,
            MinNonDeletedIdx = MinNonDeletedIdx,
            MaxNonDeletedIdx = MaxNonDeletedIdx
        };
        return newSeg;
    }

    public static int CalculateWhiteSegmentsQuantity(int capacity)
    {
        if (capacity < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity), "negative capacity");
        }
        if (capacity == 0)
        {
            return 0;
        }
        return BitOperations.Log2((uint)capacity) + 1;
    }

    /// <summary>
    /// Returns the number of trailing zeros.
    /// This is used to calculate rank from segment size (which is always a power of 2).
    /// </summary>
    public static int TrailingZeros(int x)
    {
        return BitOperations.TrailingZeroCount((uint)x);
    }
}
