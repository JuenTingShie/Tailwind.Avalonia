// Avalonia registers properties in a global registry that is not safe for parallel use: tests that create controls at
// the same time can fail at random. Run this assembly's tests one at a time.
[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]
