---
_layout: landing
---

# StringSimilarity.NET

A .NET library implementing a dozen string similarity and distance measures, including Levenshtein edit distance and its siblings, Jaro-Winkler, Longest Common Subsequence, cosine similarity, and more. It is a port of [java-string-similarity](https://github.com/tdebatty/java-string-similarity).

## Install

```shell
dotnet add package F23.StringSimilarity
```

## Quick start

```csharp
using F23.StringSimilarity;

var levenshtein = new Levenshtein();
Console.WriteLine(levenshtein.Distance("My string", "My $tring")); // 1

var jw = new JaroWinkler();
Console.WriteLine(jw.Similarity("My string", "My tsring"));
```

## Next steps

- Read the [introduction](articles/introduction.md) for an overview of every algorithm, with examples.
- Browse the [API reference](api/F23.StringSimilarity.yml).
- Find the source code, report issues, or contribute on [GitHub](https://github.com/feature23/StringSimilarity.NET).
