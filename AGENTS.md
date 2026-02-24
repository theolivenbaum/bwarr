# BWArr C# Port

This directory contains the C# port of the Black-White Array (BWArr) data structure, originally written in Go.

## Code Structure

- `src/BWArr/`: C# Source code for the library.
  - `BWArr.cs`: Main class `BWArr<T>` implementation.
  - `Segment.cs`: `Segment<T>` implementation (internal).
  - `Iterators.cs`: Iterator implementations and `IEnumerable<T>` support.
- `tests/BWArr.Tests/`: Unit tests.
  - `BWArrTests.cs`: xUnit tests covering core functionality.
- `reference/`: Original Go implementation for reference.

## Porting Details

- The Go `segment` struct is ported as `Segment<T>` class.
- `BWArr` struct is ported as `BWArr<T>` class implementing `IEnumerable<T>`.
- `CmpFunc` is replaced by `IComparer<T>`.
- Iterators are implemented using C# `IEnumerator<T>` and `IEnumerable<T>`.
- Array operations use `Span<T>` where appropriate for performance.
- Go slices are replaced by C# arrays inside `Segment<T>`, and `List<Segment<T>?>` in `BWArr<T>`.
- Sparse segments (lazy allocation) are handled by allowing nulls in `WhiteSegments` list.

## API Changes (vs Go)

- `Get` -> `TryGetValue`
- `Delete` -> `TryRemove`
- `DeleteMin` -> `TryRemoveMin`
- `DeleteMax` -> `TryRemoveMax`

## Dependencies

- .NET 10.0
- xUnit (for tests)
