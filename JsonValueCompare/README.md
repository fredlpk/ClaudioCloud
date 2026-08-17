# JsonValueCompare

An OutSystems 11 Integration Studio extension that checks whether every
**value** in JSON A also exists somewhere in JSON B - ignoring attribute
names, nesting shape, and array order. Built for mapping-validation
scenarios: you transform data from one structure to another (renaming
fields, flattening/nesting differently, changing types) and want an
automated check that no data got dropped along the way.

## Why an extension (C#) instead of native OutSystems logic

Native OutSystems structures require a JSON schema known at design time
(`Import Untyped JSON`/typed Structures). That works for comparing two
JSONs of a *known, identical* shape, but not for "compare these two
arbitrary JSON blobs regardless of shape." Doing that generically requires
walking an unknown JSON tree at runtime, which is what a C# extension with
[Json.NET](https://www.newtonsoft.com/json) (`Newtonsoft.Json`, the JSON
library OutSystems itself ships with) is for.

## How matching works

`JsonA` and `JsonB` are each recursively flattened into a bag of leaf
(scalar) values - every string, number, boolean, and date, wherever it
sits in the object/array tree. Keys and array positions are discarded.
JSON `null` is treated as "no data" and skipped on both sides. Every
value from A must then be matched to a distinct, not-yet-used equal value
in B (so a value repeated twice in A needs two occurrences in B by
default - see `IgnoreOccurrenceCount` below).

```json
A: {"firstName": "John", "yearsOld": 30}
B: {"customer": {"fullName": "John", "currentAge": 30, "country": "PT"}}
```
`IsMatch = True` - different attribute names and nesting, same values, and
extra data on the B side is fine.

Three input flags tune what counts as "equal", all addressing things that
commonly change during a mapping:

| Flag | Default | Effect |
|---|---|---|
| `CaseSensitive` | `True` | `False` makes `"John"` match `"john"`. |
| `LooseTypeMatch` | `False` | `True` makes number `5` match text `"5"`, and boolean `true` match text `"true"` - for when a mapping intentionally changes a field's data type. |
| `IgnoreOccurrenceCount` | `False` | `True` switches from "bag" matching to plain set membership: A's value just needs to exist at least once in B, even if B collapsed several A values into one. |

If this isn't the comparison you meant - e.g. you actually want
"same value at the same key/path" (attribute names *do* matter, just not
their order) rather than "same value anywhere in the document" - that's a
simpler recursive deep-equal instead of this bag-of-values approach; ask
and this can be adapted.

## Project layout

```
JsonValueCompare/
  src/
    JsonValueCompare.Core/       Pure C# comparison engine (no OutSystems dependency)
    OutSystemsExtension/         What to paste into the Integration Studio-generated project
  tests/
    JsonValueCompare.Core.Tests/ xUnit tests for the engine
```

`JsonValueCompare.Core` has no OutSystems dependency and targets
`netstandard2.0`, so it's usable as-is if you ever port this to an
OutSystems Developer Cloud (ODC) external library instead of an O11
extension.

## Validating the logic locally

This sandbox doesn't have a .NET SDK, so the algorithm was validated with
an equivalent reference implementation (15 scenarios: identical JSON,
renamed/restructured attributes, missing values, duplicate values,
type mismatches, case differences, nulls, empty documents) before being
translated into the C# below. Before wiring this into Integration Studio,
build and run the real C# tests yourself:

```
dotnet test tests/JsonValueCompare.Core.Tests
```

## Setting this up in Integration Studio

1. Install **Integration Studio** matching your OutSystems 11 environment's
   platform version (Service Studio's Downloads page, or your environment's
   `.../Tools` page), then open it and log in to your environment.
2. **File > New > Extension**. Name it `JsonValueCompare`. No database/DBMS
   is needed - this extension has no Entities.
3. In the **Actions** folder, **Add Action** named `CompareJsonValues` and
   add these parameters, in this order (order must match on the C# side):

   | Name | Data Type | Direction |
   |---|---|---|
   | `JsonA` | Text | Input |
   | `JsonB` | Text | Input |
   | `CaseSensitive` | Boolean | Input |
   | `LooseTypeMatch` | Boolean | Input |
   | `IgnoreOccurrenceCount` | Boolean | Input |
   | `IsMatch` | Boolean | Output |
   | `MissingValues` | Text | Output |
   | `MissingCount` | Integer | Output |
   | `ErrorMessage` | Text | Output |

   `MissingValues` comes back as a JSON array of the values from A that
   couldn't be found in B (e.g. `["30","Lisbon"]`) - useful for logging or
   feeding into `JSONDeserialize` for a proper OutSystems list.
4. Click **Edit Source Code (.NET)** to generate the stubs and open the
   solution in Visual Studio.
5. Add `src/JsonValueCompare.Core/JsonValueComparer.cs` (or a project
   reference to `JsonValueCompare.Core.csproj`) to the generated project,
   and add a reference to `Newtonsoft.Json` - either via NuGet, or by
   referencing the `Newtonsoft.Json.dll` already shipped alongside
   `OutSystems.HubEdition.RuntimePlatform.dll` in your Platform Server
   installation (check the generated project's existing references first;
   OutSystems extensions often already resolve it).
6. Open the generated `JsonValueCompare.cs` file. Integration Studio will
   have created a `MssCompareJsonValues(...)` method stub matching the
   parameters from step 3 (named `ssJsonA`, `ssJsonB`, etc. - see
   [Extension Source Files](https://github.com/outsystems/docs-product/blob/master/src/integration-with-systems/integration-studio/getting-started/extension-source-files.md)
   for this naming convention). Replace its body with the implementation in
   `src/OutSystemsExtension/JsonValueCompare.cs` from this repo, keeping
   Integration Studio's own signature if it differs in casing/order from
   what's shown there.
7. Build the solution in Visual Studio to produce the extension DLL.
8. Back in Integration Studio, **1-Click Publish** to deploy the extension
   to your environment.
9. In Service Studio, add `JsonValueCompare` as a module dependency, drag
   `CompareJsonValues` into a flow, feed it your two JSON texts (e.g. from
   `JSONSerialize` on a Structure, or straight from an API response), and
   branch on `IsMatch`.

## Known limitations

- Extremely large numbers (beyond .NET `decimal` range) will produce an
  `ErrorMessage` instead of a comparison result.
- This compares *values only*, as asked - it intentionally cannot tell you
  *which* attribute in A a missing value came from, only the value itself,
  since attribute names are discarded by design.
