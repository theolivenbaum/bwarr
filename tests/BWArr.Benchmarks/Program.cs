using System;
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
    public class BWArrBenchmarks
    {
        [Params(10_000, 100_000)]
        public int N;

        private long[] _preparedData;
        private BWArr<long> _bwaFull;

        [GlobalSetup]
        public void GlobalSetup()
        {
            var r = new Random(42);
            _preparedData = new long[N];
            for (int i = 0; i < N; i++)
            {
                _preparedData[i] = r.NextInt64();
            }

            _bwaFull = new BWArr<long>();
            foreach (var item in _preparedData)
            {
                _bwaFull.Insert(item);
            }
        }

        [Benchmark]
        public void Insert()
        {
            var bwa = new BWArr<long>(capacity: N);
            foreach (var item in _preparedData)
            {
                bwa.Insert(item);
            }
        }

        [Benchmark]
        public void HasFound()
        {
            foreach (var item in _preparedData)
            {
                _bwaFull.Has(item);
            }
        }

        [Benchmark]
        public void TryGetValueFound()
        {
             foreach (var item in _preparedData)
            {
                _bwaFull.TryGetValue(item, out _);
            }
        }

        [Benchmark]
        public void Min()
        {
            for (int i = 0; i < N; i++)
            {
                _bwaFull.Min(out _);
            }
        }

        [Benchmark]
        public void Max()
        {
            for (int i = 0; i < N; i++)
            {
                _bwaFull.Max(out _);
            }
        }

        [Benchmark]
        public void TryRemove()
        {
            // Note: This measures Insert + TryRemove because we need to repopulate the collection.
            var bwa = new BWArr<long>(capacity: N);
            foreach (var item in _preparedData)
            {
                bwa.Insert(item);
            }

             foreach (var item in _preparedData)
            {
                bwa.TryRemove(item, out _);
            }
        }

        [Benchmark]
        public void Ascend()
        {
            foreach (var item in _bwaFull.Ascend())
            {
                // no-op
            }
        }

        [Benchmark]
        public void UnorderedWalk()
        {
             foreach (var item in _bwaFull.UnorderedWalk())
            {
                // no-op
            }
        }
    }
}
