using RabbitDbTests;
using Xunit;
using Xunit.Sdk;
using Xunit.v3;

[assembly: AssemblyFixture(typeof(DatabaseFixture))]

// RabbitDB keeps static state across sessions (current dialect, per-type SQL and schema caches): run tests one at a time.
[assembly: Parallelization(Mode = ParallelMode.None)]
