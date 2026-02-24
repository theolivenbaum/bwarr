using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace BWArr.Tests;

public class BWArrTests
{
    [Fact]
    public void TestInsert()
    {
        var bwa = new BWArr<long>();
        bwa.Insert(42);
        bwa.Insert(17);
        bwa.Insert(99);

        Assert.Equal(3, bwa.Count);
        Assert.True(bwa.Has(42));
        Assert.True(bwa.Has(17));
        Assert.True(bwa.Has(99));
        Assert.False(bwa.Has(0));
    }

    [Fact]
    public void TestNewFromSlice()
    {
        var input = new long[] { 10, 9, 8, 7, 6, 5, 4, 3, 2, 1 };
        var bwa = new BWArr<long>(input);

        Assert.Equal(10, bwa.Count);
        var sorted = bwa.Ascend().ToList();
        var expected = input.OrderBy(x => x).ToList();

        Assert.Equal(expected, sorted);
    }

    [Fact]
    public void TestDelete()
    {
        var bwa = new BWArr<long>();
        bwa.Insert(23);
        bwa.Insert(42);
        bwa.Insert(17);

        Assert.True(bwa.TryRemove(42, out var deleted));
        Assert.Equal(42, deleted);
        Assert.Equal(2, bwa.Count);
        Assert.False(bwa.Has(42));

        Assert.True(bwa.TryRemove(17, out deleted));
        Assert.Equal(17, deleted);

        Assert.True(bwa.TryRemove(23, out deleted));
        Assert.Equal(23, deleted);

        Assert.Equal(0, bwa.Count);
    }

    [Fact]
    public void TestDeleteStability()
    {
        var bwa = new BWArr<StabVal>(new StabValComparer());
        var elements = new StabVal[]
        {
            new(23, 0),
            new(23, 1),
            new(23, 2),
            new(23, 3),
            new(23, 4),
        };

        foreach (var e in elements) bwa.Insert(e);

        for (int i = 0; i < elements.Length; i++)
        {
            Assert.True(bwa.TryRemove(new StabVal(23, 0), out var deleted));
            Assert.Equal(i, deleted.Seq);
        }
    }

    [Fact]
    public void TestReplaceOrInsert()
    {
        var bwa = new BWArr<TestStruct>(new TestStructComparer());
        bwa.Insert(new TestStruct(23, "A"));
        bwa.Insert(new TestStruct(42, "Foo"));

        var toReplace = new TestStruct(42, "Bar"); // I=42 matches
        bool replaced = bwa.ReplaceOrInsert(toReplace, out var old);

        Assert.True(replaced);
        Assert.Equal("Foo", old.Lbl);

        Assert.True(bwa.TryGetValue(new TestStruct(42, ""), out var current));
        Assert.Equal("Bar", current.Lbl);

        // Insert new
        var toInsert = new TestStruct(99, "Baz");
        replaced = bwa.ReplaceOrInsert(toInsert, out old);
        Assert.False(replaced);
        Assert.True(bwa.Has(toInsert));
    }

    [Fact]
    public void TestMinMax()
    {
        var bwa = new BWArr<long>();
        long[] elems = { 24, 42, 23, 27, 23, 7, 61 };
        foreach(var e in elems) bwa.Insert(e);

        Assert.True(bwa.Min(out var min));
        Assert.Equal(7, min);

        Assert.True(bwa.Max(out var max));
        Assert.Equal(61, max);

        Assert.True(bwa.TryRemoveMin(out var delMin));
        Assert.Equal(7, delMin);

        Assert.True(bwa.TryRemoveMax(out var delMax));
        Assert.Equal(61, delMax);

        Assert.True(bwa.Min(out min));
        Assert.Equal(23, min);
    }

    [Fact]
    public void TestAscend()
    {
        var bwa = new BWArr<long>();
        long[] elems = { 11, 7, 17, 13, 19, 7, 4 };
        foreach(var e in elems) bwa.Insert(e);

        var sorted = bwa.Ascend().ToList();
        var expected = elems.OrderBy(x => x).ToList();
        Assert.Equal(expected, sorted);
    }

    [Fact]
    public void TestDescend()
    {
        var bwa = new BWArr<long>();
        long[] elems = { 11, 7, 17, 13, 19, 7, 4 };
        foreach(var e in elems) bwa.Insert(e);

        var sorted = bwa.Descend().ToList();
        var expected = elems.OrderByDescending(x => x).ToList();
        Assert.Equal(expected, sorted);
    }

    [Fact]
    public void TestAscendRange()
    {
        var bwa = new BWArr<long>();
        for(int i=0; i<20; i++) bwa.Insert(i);

        // Range [5, 10)
        var range = bwa.AscendRange(5, 10).ToList();
        var expected = Enumerable.Range(5, 5).Select(x => (long)x).ToList();
        Assert.Equal(expected, range);
    }

    [Fact]
    public void TestDescendRange()
    {
        var bwa = new BWArr<long>();
        for(int i=0; i<20; i++) bwa.Insert(i);

        // Range [5, 10) Descending -> 9, 8, 7, 6, 5
        // DescendRange(greaterOrEqual, lessThan) -> elements >= 5 AND < 10, in descending order.
        var range = bwa.DescendRange(5, 10).ToList();
        var expected = new List<long> { 9, 8, 7, 6, 5 };
        Assert.Equal(expected, range);
    }

    [Fact]
    public void TestAscendGreaterOrEqual()
    {
        var bwa = new BWArr<long>();
        for(int i=0; i<20; i++) bwa.Insert(i);

        var res = bwa.AscendGreaterOrEqual(15).ToList();
        var expected = Enumerable.Range(15, 5).Select(x => (long)x).ToList();
        Assert.Equal(expected, res);
    }

    [Fact]
    public void TestAscendLessThan()
    {
        var bwa = new BWArr<long>();
        for(int i=0; i<20; i++) bwa.Insert(i);

        var res = bwa.AscendLessThan(5).ToList();
        var expected = Enumerable.Range(0, 5).Select(x => (long)x).ToList();
        Assert.Equal(expected, res);
    }

    [Fact]
    public void TestUnorderedWalk()
    {
        var bwa = new BWArr<long>();
        var input = Enumerable.Range(0, 100).Select(x => (long)x).ToArray();
        foreach(var i in input) bwa.Insert(i);

        var collected = bwa.UnorderedWalk().OrderBy(x => x).ToList();
        Assert.Equal(input.OrderBy(x=>x).ToList(), collected);
    }

    [Fact]
    public void TestClear()
    {
        var bwa = new BWArr<long>();
        bwa.Insert(1);
        bwa.Clear();
        Assert.Equal(0, bwa.Count);
        Assert.False(bwa.Has(1));
    }

    [Fact]
    public void TestClone()
    {
        var bwa = new BWArr<long>();
        bwa.Insert(1);
        var clone = bwa.Clone();

        Assert.True(clone.Has(1));
        bwa.Insert(2);
        Assert.False(clone.Has(2));
    }

    [Fact]
    public void TestCompact()
    {
        var bwa = new BWArr<long>();
        bwa.Insert(1);
        bwa.Compact(); // Should not crash
        Assert.True(bwa.Has(1));
    }

    // Helpers
    record struct StabVal(int Val, int Seq);
    class StabValComparer : IComparer<StabVal>
    {
        public int Compare(StabVal x, StabVal y)
        {
            return x.Val.CompareTo(y.Val);
        }
    }

    struct TestStruct
    {
        public int I;
        public string Lbl;
        public TestStruct(int i, string lbl) { I = i; Lbl = lbl; }
    }
    class TestStructComparer : IComparer<TestStruct>
    {
        public int Compare(TestStruct x, TestStruct y)
        {
            return x.I.CompareTo(y.I);
        }
    }
}
