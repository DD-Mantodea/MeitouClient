namespace Meitou.Tests.Modding;

/// <summary>Tests that mutate process-wide generation loaders run outside the parallel simulation suite.</summary>
[CollectionDefinition("GlobalModLoaders", DisableParallelization = true)]
public sealed class GlobalModLoaderCollection;
