---
name: c-sharp-15
description: >-
  C# 15 language features for .NET 11 projects: union types, closed hierarchies,
  collection expression constructor arguments (with(...)), extension indexers,
  and labeled break/continue. Use when writing or reviewing C# 15 syntax,
  discriminated unions, or control-flow changes that replace goto/flag workarounds.
---

# C# 15 for coding agents

Target `net11.0` (C# 15 is the default language version for .NET 11). Prefer the
features below over older patterns when they fit the task.

## Union types

Declare a value that is exactly one of several case types. The compiler provides
implicit conversions from each case and requires exhaustive `switch` expressions.

```csharp
public record class Cat(string Name);
public record class Dog(string Name);
public record class Bird(string Name);

public union Pet(Cat, Dog, Bird);

Pet pet = new Dog("Rex");
string name = pet switch
{
    Dog d => d.Name,
    Cat c => c.Name,
    Bird b => b.Name,
};
```

## Closed hierarchies

Mark a class `closed` when subclasses must live in the same assembly. The
compiler then treats a complete `switch` over direct descendants as exhaustive.

```csharp
public closed record class GateState;
public record class Closed : GateState;
public record class Open(float Percent) : GateState;
```

## Collection expression arguments

Pass constructor or factory arguments with a leading `with(...)` element inside
a collection expression (capacity, comparers, and similar).

```csharp
HashSet<string> set =
[
    with(StringComparer.OrdinalIgnoreCase),
    "Hello",
    "HELLO",
];
```

## Extension indexers and labeled break/continue

- Declare indexers inside an `extension` block when the receiver type cannot
  own the indexer itself.
- Use labeled `break` / `continue` to exit or resume a specific enclosing loop
  instead of boolean flags or `goto`.

## Guards

- Memory-safety rule changes remain a **preview** opt-in; do not enable them
  unless the project explicitly asks.
- Do not invent C# 15 APIs that are not listed here or in Microsoft's
  "What's new in C# 15" docs.
