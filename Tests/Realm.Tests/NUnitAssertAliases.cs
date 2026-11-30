// TEMPORARY (xUnit migration, step 1): the tests run on xUnit v3 but still use NUnit's constraint-based assertions,
// which work outside an NUnit run. The aliases take precedence over `using Xunit;`, so `Assert` is NUnit's here.
// Remove this file, and the NUnit package reference, once the assertions are converted to xUnit.
global using Assert = NUnit.Framework.Assert;
global using CollectionAssert = NUnit.Framework.CollectionAssert;
global using Does = NUnit.Framework.Does;
global using Is = NUnit.Framework.Is;
global using TestCaseData = NUnit.Framework.TestCaseData;
global using Throws = NUnit.Framework.Throws;
