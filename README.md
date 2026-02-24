# BWArr (C# Port)

This is a C# port of the Black-White Array (BWArr), a fast, ordered data structure based on arrays with ***$O(\log N)$*** **memory allocations**.

## What is it?

BWArr is a sorted multiset that supports efficient insertions, deletions, and searches with amortized $O(\log N)$ complexity. It is cache-friendly and minimizes memory allocations.

Original Go Implementation: [github.com/dronnix/bwarr](https://github.com/dronnix/bwarr)

## Key features:
- $O(\log N)$ memory allocations for Inserts.
- Fast insert, delete, and search operations $O(\log N)$ time amortized complexity.
- Array-based and pointerless makes it CPU-friendly: cache locality / sequential iteration / etc.
- Supports duplicate elements natively (multiset behavior).
- Low memory overhead.

## Installation

Add the library to your .NET project (requires .NET 10.0 or higher).

## Usage

### Basic Example

```csharp
using System;
using BWArr;

// Create a BWArr for integers (uses Comparer<int>.Default)
var bwa = new BWArr<int>();

// Insert elements
bwa.Insert(42);
bwa.Insert(17);
bwa.Insert(99);
bwa.Insert(23);
bwa.Insert(8);

Console.WriteLine($"Length: {bwa.Count}"); // Output: Length: 5

// Get an element
if (bwa.TryGetValue(42, out var val))
{
    Console.WriteLine($"Found: {val}"); // Output: Found: 42
}

// Delete an element
if (bwa.TryRemove(17, out var deleted))
{
    Console.WriteLine($"Deleted: {deleted}"); // Output: Deleted: 17
}

// Iterate in ascending order
Console.WriteLine("Elements in sorted order:");
foreach (var item in bwa)
{
    Console.WriteLine($"  {item}");
}
// Output:
//   8
//   23
//   42
//   99
```

### Advanced Iteration

```csharp
// Iterate elements >= 20
foreach (var item in bwa.AscendGreaterOrEqual(20))
{
    Console.WriteLine(item);
}

// Iterate in descending order
foreach (var item in bwa.Descend())
{
    Console.WriteLine(item);
}

// Iterate range [10, 50)
foreach (var item in bwa.AscendRange(10, 50))
{
    Console.WriteLine(item);
}
```
