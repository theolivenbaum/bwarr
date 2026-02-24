using System;
using System.Collections.Generic;
using System.Linq;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;
using BWArr;

namespace BWArr.Benchmarks
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var summary = BenchmarkRunner.Run<BWArrBenchmarks>();
        }
    }

    [MemoryDiagnoser]
    [SimpleJob(launchCount: 1, warmupCount: 1, iterationCount: 3)] // Keep it short for verification
    [GroupBenchmarksBy(BenchmarkDotNet.Configs.BenchmarkLogicalGroupRule.ByCategory)] // Group by category for easier comparison
    public class BWArrBenchmarks
    {
        [Params(10_000)] // Short run.
        public int N;

        private long[] _preparedData;
        private BWArr<long> _bwaFull;
        private List<long> _listFull;
        private HashSet<long> _hashSetFull;
        private SortedSet<long> _sortedSetFull;

        [GlobalSetup]
        public void GlobalSetup()
        {
            var r = new Random(42);
            _preparedData = new long[N];
            for (int i = 0; i < N; i++)
            {
                _preparedData[i] = r.NextInt64();
            }

            // Setup Full Collections
            _bwaFull = new BWArr<long>();
            _listFull = new List<long>(N);
            _hashSetFull = new HashSet<long>(N);
            _sortedSetFull = new SortedSet<long>();

            foreach (var item in _preparedData)
            {
                _bwaFull.Insert(item);
                _listFull.Add(item);
                _hashSetFull.Add(item);
                _sortedSetFull.Add(item);
            }
        }

        // --- Insert ---

        [BenchmarkCategory("Insert")]
        [Benchmark(Baseline = true)]
        public void BWArr_Insert()
        {
            var bwa = new BWArr<long>(capacity: N);
            foreach (var item in _preparedData)
            {
                bwa.Insert(item);
            }
        }

        [BenchmarkCategory("Insert")]
        [Benchmark]
        public void List_Insert()
        {
            var list = new List<long>(N);
            foreach (var item in _preparedData)
            {
                list.Add(item);
            }
        }

        [BenchmarkCategory("Insert")]
        [Benchmark]
        public void HashSet_Insert()
        {
            var set = new HashSet<long>(N);
            foreach (var item in _preparedData)
            {
                set.Add(item);
            }
        }

        [BenchmarkCategory("Insert")]
        [Benchmark]
        public void SortedSet_Insert()
        {
            var set = new SortedSet<long>();
            foreach (var item in _preparedData)
            {
                set.Add(item);
            }
        }

        // --- Contains ---

        [BenchmarkCategory("Contains")]
        [Benchmark(Baseline = true)]
        public void BWArr_Contains()
        {
            foreach (var item in _preparedData)
            {
                _bwaFull.Has(item);
            }
        }

        [BenchmarkCategory("Contains")]
        [Benchmark]
        public void List_Contains()
        {
            foreach (var item in _preparedData)
            {
                _listFull.Contains(item);
            }
        }

        [BenchmarkCategory("Contains")]
        [Benchmark]
        public void HashSet_Contains()
        {
            foreach (var item in _preparedData)
            {
                _hashSetFull.Contains(item);
            }
        }

        [BenchmarkCategory("Contains")]
        [Benchmark]
        public void SortedSet_Contains()
        {
            foreach (var item in _preparedData)
            {
                _sortedSetFull.Contains(item);
            }
        }

        // --- Min ---

        [BenchmarkCategory("Min")]
        [Benchmark(Baseline = true)]
        public void BWArr_Min()
        {
             _bwaFull.Min(out _);
        }

        [BenchmarkCategory("Min")]
        [Benchmark]
        public void List_Min()
        {
            _listFull.Min();
        }

        [BenchmarkCategory("Min")]
        [Benchmark]
        public void SortedSet_Min()
        {
            var min = _sortedSetFull.Min;
        }

        // --- Max ---

        [BenchmarkCategory("Max")]
        [Benchmark(Baseline = true)]
        public void BWArr_Max()
        {
            _bwaFull.Max(out _);
        }

        [BenchmarkCategory("Max")]
        [Benchmark]
        public void List_Max()
        {
            _listFull.Max();
        }

        [BenchmarkCategory("Max")]
        [Benchmark]
        public void SortedSet_Max()
        {
            var max = _sortedSetFull.Max;
        }

        // --- Remove ---

        [BenchmarkCategory("Remove")]
        [Benchmark(Baseline = true)]
        public void BWArr_RemoveAll()
        {
            // BWArr.Clone is O(N)
            var bwa = _bwaFull.Clone();
            foreach (var item in _preparedData)
            {
                bwa.TryRemove(item, out _);
            }
        }

        [BenchmarkCategory("Remove")]
        [Benchmark]
        public void List_RemoveAll()
        {
            // List copy constructor is O(N)
            var list = new List<long>(_listFull);
            foreach (var item in _preparedData)
            {
                list.Remove(item);
            }
        }

        [BenchmarkCategory("Remove")]
        [Benchmark]
        public void HashSet_RemoveAll()
        {
            // HashSet copy constructor is O(N)
            var set = new HashSet<long>(_hashSetFull);
            foreach (var item in _preparedData)
            {
                set.Remove(item);
            }
        }

        [BenchmarkCategory("Remove")]
        [Benchmark]
        public void SortedSet_RemoveAll()
        {
            // SortedSet copy constructor
            var set = new SortedSet<long>(_sortedSetFull);
            foreach (var item in _preparedData)
            {
                set.Remove(item);
            }
        }

        // --- Iteration (Ascending / Sorted) ---

        [BenchmarkCategory("Ascend")]
        [Benchmark(Baseline = true)]
        public void BWArr_Ascend()
        {
            foreach (var item in _bwaFull.Ascend()) { }
        }

        [BenchmarkCategory("Ascend")]
        [Benchmark]
        public void List_SortAndIterate()
        {
            var list = new List<long>(_listFull);
            list.Sort();
            foreach (var item in list) { }
        }

        [BenchmarkCategory("Ascend")]
        [Benchmark]
        public void SortedSet_Iterate()
        {
            foreach (var item in _sortedSetFull) { }
        }
    }
}
