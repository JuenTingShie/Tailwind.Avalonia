# Comparison with Tailwind CSS

Finds classes that work in Tailwind CSS and not in TwClass, and the other way around. Run it after a change to which classes the library takes, and after an update of Tailwind.

```shell
npm ci --prefix editors/class-list
npm ci --prefix samples/TwClass.Sample.Web
node tools/tailwind-comparison/compare.mjs
```

It needs Google Chrome, .NET and Node.js, and takes about a minute. Add `--all` to see every class of a group and not only the first ones.

## How it works

1. `names.mjs` makes about 540,000 class names: Tailwind's own list, each prefix of Tailwind with many values, each class that ends in a number with other forms of numbers (`p-02`, `p-1e2`), values in brackets, and variants.
2. Tailwind makes the CSS of each name, or none when it does not know it. The version is the one in `editors/class-list/package.json`.
3. Chrome checks that CSS, because Tailwind takes almost any value in brackets. `w-[red]` makes CSS that no browser uses, so it counts as not working.
4. The class list tool sets each name on one of every kind of control. A name works when one of them takes it without a warning.

It compares which classes work, not what they look like. The render tests and the tests of each class do that.

## Accepted differences

`differences.json` has the differences that are known, with the reason for each group. `only` says which side takes the classes, and `classes` has regular expressions for the whole name. The first one that matches counts.

The command fails when it finds a difference that is not in the file, and when an expression in the file matches nothing any more. Then fix the library, or add or remove an entry.

A reason that starts with "Not yet" or ends with "To be aligned" is a difference that can still be fixed.
