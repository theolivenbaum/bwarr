using System;
using System.Collections;
using System.Collections.Generic;

namespace BWArr;

public partial class BWArr<T>
{
    // Ascend: Default GetEnumerator
    public IEnumerator<T> GetEnumerator()
    {
        return CreateAscIteratorBegin();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    public IEnumerable<T> Ascend() => this;

    public IEnumerable<T> AscendGreaterOrEqual(T elem)
    {
        return new EnumerableWrapper(() => CreateAscIteratorGTOE(elem));
    }

    public IEnumerable<T> AscendLessThan(T elem)
    {
        return new EnumerableWrapper(() => CreateAscIteratorLess(elem));
    }

    public IEnumerable<T> AscendRange(T greaterOrEqual, T lessThan)
    {
        return new EnumerableWrapper(() => CreateAscIteratorFromTo(greaterOrEqual, lessThan));
    }

    public IEnumerable<T> Descend()
    {
        return new EnumerableWrapper(() => CreateDescIteratorEnd());
    }

    public IEnumerable<T> DescendGreaterOrEqual(T elem)
    {
        return new EnumerableWrapper(() => CreateDescIteratorGTOE(elem));
    }

    public IEnumerable<T> DescendLessThan(T elem)
    {
        return new EnumerableWrapper(() => CreateDescIteratorLess(elem));
    }

    public IEnumerable<T> DescendRange(T greaterOrEqual, T lessThan)
    {
        return new EnumerableWrapper(() => CreateDescIteratorFromTo(greaterOrEqual, lessThan));
    }

    // Helper wrapper to creating IEnumerable
    private class EnumerableWrapper : IEnumerable<T>
    {
        private readonly Func<IEnumerator<T>> _factory;
        public EnumerableWrapper(Func<IEnumerator<T>> factory) => _factory = factory;
        public IEnumerator<T> GetEnumerator() => _factory();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    private class SegmentIterator
    {
        public Segment<T> Seg;
        public int Index;
        public int End;

        public SegmentIterator(Segment<T> seg, int index, int end)
        {
            Seg = seg;
            Index = index;
            End = end;
        }

        public bool Next()
        {
            int idx = Seg.NextNonDeletedAfter(Index);
            if (idx > End)
            {
                return false;
            }
            Index = idx;
            return true;
        }

        public bool Prev()
        {
            int idx = Seg.PrevNonDeletedBefore(Index);
            if (idx < End)
            {
                return false;
            }
            Index = idx;
            return true;
        }
    }

    private class MergeIterator : IEnumerator<T>
    {
        private List<SegmentIterator> _segIters;
        private readonly IComparer<T> _comparer;
        private readonly bool _descending;
        private T _current = default!;

        public MergeIterator(List<SegmentIterator> segIters, IComparer<T> comparer, bool descending)
        {
            _segIters = segIters;
            _comparer = comparer;
            _descending = descending;
            SortIters();
        }

        public T Current => _current;
        object IEnumerator.Current => Current;

        public bool MoveNext()
        {
            if (_segIters.Count == 0) return false;

            var top = _segIters[0];
            _current = top.Seg.Elements[top.Index];

            // Advance
            bool hasMore;
            if (!_descending)
                hasMore = top.Next();
            else
                hasMore = top.Prev();

            if (!hasMore)
            {
                _segIters.RemoveAt(0);
            }
            else
            {
                // Re-sort (sink down)
                // Simple bubble down logic since only top element changed
                if (_segIters.Count > 1)
                {
                    int i = 0;
                    while (i < _segIters.Count - 1)
                    {
                        if (CompareSegIters(_segIters[i], _segIters[i + 1]) <= 0)
                        {
                            break;
                        }
                        // Swap
                        var tmp = _segIters[i];
                        _segIters[i] = _segIters[i + 1];
                        _segIters[i + 1] = tmp;
                        i++;
                    }
                }
            }
            return true;
        }

        private int CompareSegIters(SegmentIterator s1, SegmentIterator s2)
        {
            // Note: In descending mode, we want larger elements first.
            // But CompareSegIters is used for sorting the List.
            // If descending, we iterate elements from largest to smallest.
            // So the "head" of the list should be the largest element.
            // So we sort DESCENDING.

            // Go SortFunc for Ascending: func(s1, s2) { return cmp(s1.val, s2.val) } -> Ascending sort.
            // Go SortFunc for Descending: func(s1, s2) { return cmp(s2.val, s1.val) } -> Descending sort.

            int res = _comparer.Compare(s1.Seg.Elements[s1.Index], s2.Seg.Elements[s2.Index]);
            return _descending ? -res : res;
        }

        private void SortIters()
        {
            _segIters.Sort(CompareSegIters);
        }

        public void Reset() { throw new NotSupportedException(); }
        public void Dispose() { }
    }

    // Factory methods

    private IEnumerator<T> CreateAscIteratorBegin()
    {
        var segIters = new List<SegmentIterator>();
        for (int i = 0; i < WhiteSegments.Count; i++)
        {
            if ((_total & (1 << i)) == 0) continue;
            var seg = WhiteSegments[i]!;
            int idx = seg.MinNonDeletedIndex();
            int end = seg.MaxNonDeletedIndex();
            // Check if segment has elements
            if (idx > end) continue; // Or idx == -1? MinNonDeletedIndex returns -1 if empty.
            if (idx < 0) continue;

            segIters.Add(new SegmentIterator(seg, idx, end));
        }
        return new MergeIterator(segIters, _comparer, false);
    }

    private IEnumerator<T> CreateAscIteratorGTOE(T elem)
    {
        var segIters = new List<SegmentIterator>();
        for (int i = 0; i < WhiteSegments.Count; i++)
        {
            if ((_total & (1 << i)) == 0) continue;
            var seg = WhiteSegments[i]!;
            int idx = seg.FindGTOE(_comparer, elem);
            if (idx < 0) continue;
            int end = seg.MaxNonDeletedIndex();

            segIters.Add(new SegmentIterator(seg, idx, end));
        }
        return new MergeIterator(segIters, _comparer, false);
    }

    private IEnumerator<T> CreateAscIteratorLess(T elem)
    {
        var segIters = new List<SegmentIterator>();
        for (int i = 0; i < WhiteSegments.Count; i++)
        {
            if ((_total & (1 << i)) == 0) continue;
            var seg = WhiteSegments[i]!;
            int end = seg.FindLess(_comparer, elem);
            if (end < 0) continue;
            int idx = seg.MinNonDeletedIndex();

            segIters.Add(new SegmentIterator(seg, idx, end));
        }
        return new MergeIterator(segIters, _comparer, false);
    }

    private IEnumerator<T> CreateAscIteratorFromTo(T from, T to)
    {
        var segIters = new List<SegmentIterator>();
        for (int i = 0; i < WhiteSegments.Count; i++)
        {
            if ((_total & (1 << i)) == 0) continue;
            var seg = WhiteSegments[i]!;
            int end = seg.FindLess(_comparer, to);
            if (end < 0) continue;
            int begin = seg.FindGTOE(_comparer, from);
            if (begin < 0) continue;
            // Also verify begin <= end?
            // Go logic:
            // if begin > end logic is implicitly handled?
            // next() calls nextNonDeletedAfter.
            // if begin > end, iterator will yield nothing?
            // SegmentIterator.Next() checks idx > End.
            // If begin > end, initial Index > End?

            // Wait, FindLess returns index of element < to.
            // FindGTOE returns index of element >= from.
            // If range is valid, begin <= end.
            if (begin > end) continue;

            segIters.Add(new SegmentIterator(seg, begin, end));
        }
        return new MergeIterator(segIters, _comparer, false);
    }

    private IEnumerator<T> CreateDescIteratorEnd()
    {
        var segIters = new List<SegmentIterator>();
        for (int i = 0; i < WhiteSegments.Count; i++)
        {
            if ((_total & (1 << i)) == 0) continue;
            var seg = WhiteSegments[i]!;
            int idx = seg.MaxNonDeletedIndex();
            int end = seg.MinNonDeletedIndex();
            if (idx < 0) continue;

            segIters.Add(new SegmentIterator(seg, idx, end));
        }
        return new MergeIterator(segIters, _comparer, true);
    }

    private IEnumerator<T> CreateDescIteratorGTOE(T elem)
    {
        var segIters = new List<SegmentIterator>();
        for (int i = 0; i < WhiteSegments.Count; i++)
        {
            if ((_total & (1 << i)) == 0) continue;
            var seg = WhiteSegments[i]!;
            int end = seg.FindGTOE(_comparer, elem);
            if (end < 0) continue;
            int idx = seg.MaxNonDeletedIndex();

            segIters.Add(new SegmentIterator(seg, idx, end));
        }
        return new MergeIterator(segIters, _comparer, true);
    }

    private IEnumerator<T> CreateDescIteratorLess(T elem)
    {
        var segIters = new List<SegmentIterator>();
        for (int i = 0; i < WhiteSegments.Count; i++)
        {
            if ((_total & (1 << i)) == 0) continue;
            var seg = WhiteSegments[i]!;
            int idx = seg.FindLess(_comparer, elem);
            if (idx < 0) continue;
            int end = seg.MinNonDeletedIdx; // Access field directly as min index bound?
            // Go: end := bwa.whiteSegments[i].minNonDeletedIdx
            // Wait, minNonDeletedIdx field vs method MinNonDeletedIndex() which scans for actual.
            // Go uses minNonDeletedIdx field for DescIteratorLess end.
            // But SegmentIterator Prev() checks against End.
            // If we use field, it might point to deleted element if not updated?
            // MinNonDeletedIndex() updates the field.
            // So we should probably use MinNonDeletedIndex().
            // But in Descending, we go from idx down to end.
            // If end points to something we stop BEFORE it?
            // SegmentIterator.Prev: idx < End -> false.
            // So we stop when we go below End.
            // So End must be the minimum valid index we want to reach.
            // If we want to reach the very first element, End should be MinNonDeletedIndex().

            end = seg.MinNonDeletedIndex();
            if (idx < end) continue;

            segIters.Add(new SegmentIterator(seg, idx, end));
        }
        return new MergeIterator(segIters, _comparer, true);
    }

    private IEnumerator<T> CreateDescIteratorFromTo(T from, T to)
    {
        var segIters = new List<SegmentIterator>();
        for (int i = 0; i < WhiteSegments.Count; i++)
        {
            if ((_total & (1 << i)) == 0) continue;
            var seg = WhiteSegments[i]!;
            int end = seg.FindGTOE(_comparer, from);
            if (end < 0) continue;
            int begin = seg.FindLess(_comparer, to);
            if (begin < 0) continue;

            if (begin < end) continue;

            segIters.Add(new SegmentIterator(seg, begin, end));
        }
        return new MergeIterator(segIters, _comparer, true);
    }
}
