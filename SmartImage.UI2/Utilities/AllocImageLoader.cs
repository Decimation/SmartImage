// Author: Deci | Project: SmartImage.UI2 | Name: AllocImageLoader.cs

using System;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using AsyncImageLoader;
using AsyncImageLoader.Core.Caching;
using AsyncImageLoader.Core.Pipeline;
using AsyncImageLoader.Core.Sources;
using SmartImage.Lib.Images.Alloc;

namespace SmartImage.UI2.Utilities;

/// <summary>
/// AsyncImageLoader pipeline that can load <see cref="IAllocImage"/> instances directly from their
/// already-allocated source buffer (via <see cref="IAllocImage.GetSource"/>, which wraps the buffer without copying),
/// in addition to the default URL/file/storage/asset sources.
/// </summary>
/// <remarks>
/// <see cref="AdvancedImage.Source"/> is a <see cref="string"/>, so instances are exposed through opaque
/// <c>alloc://</c> keys obtained from <see cref="GetKey"/>.
/// </remarks>
public static class AllocImageLoader
{

	public const string ALLOC_SCHEME = "alloc://";

	private static long s_nextId;

	// Forward map is weak so registered images are not kept alive by the registry
	private static readonly ConcurrentDictionary<string, WeakReference<IAllocImage>> s_registry = new();

	// Reverse map: one stable key per instance (so the pipeline's memory cache is hit on reselection)
	private static readonly ConditionalWeakTable<IAllocImage, string> s_keys = new();

	private static readonly ImageLoaderPipeline s_pipeline = ImageLoaderPipelineBuilder.RamCached(new MemoryImageCacheOptions
	                                                                                   {
		                                                                                   MaxItems          = 256,
		                                                                                   SlidingExpiration = TimeSpan.FromMinutes(10)
	                                                                                   })
	                                                                                   .UseSourceResolver(new CompositeImageSourceResolver(
		                                                                                                      new AllocImageSourceResolver(),

		                                                                                                      // Defaults, which the builder would otherwise use
		                                                                                                      new FileImageSourceResolver(),
		                                                                                                      new StorageImageSourceResolver(),
		                                                                                                      new AvaloniaAssetSourceResolver())
	                                                                                   ).Build();

	public static IAsyncImageLoader Loader => s_pipeline;

	/// <returns>A stable <c>alloc://</c> key for <paramref name="allocImg"/> usable as an image source</returns>
	public static string GetKey(IAllocImage allocImg)
	{
		return s_keys.GetValue(allocImg, static ai =>
		{
			var key = $"{ALLOC_SCHEME}{Interlocked.Increment(ref s_nextId)}";
			s_registry[key] = new WeakReference<IAllocImage>(ai);
			return key;
		});
	}

	public static void ClearCache()
	{
		s_pipeline.ClearMemoryCache();

		// Drop entries whose images have been collected
		foreach (var (key, weak) in s_registry) {
			if (!weak.TryGetTarget(out _)) {
				s_registry.TryRemove(key, out _);
			}
		}
	}

	private sealed class AllocImageSourceResolver : IImageSourceResolver
	{

		public Task<ResolvedImageSource?> ResolveAsync(ImageLoadRequest request, CancellationToken ct)
		{
			var src = request.Source;

			if (src is null || !src.StartsWith(ALLOC_SCHEME, StringComparison.Ordinal)) {
				// Not ours: let the next resolver / HTTP transport handle it
				return Task.FromResult<ResolvedImageSource?>(null);
			}

			if (!s_registry.TryGetValue(src, out var weak)
			    || !weak.TryGetTarget(out var allocImg)
			    || !allocImg.HasSource) {
				s_registry.TryRemove(src, out _);
				throw new InvalidOperationException($"{src} is no longer available");
			}

			// Non-copying MemoryStream over the existing buffer; the pipeline disposes it after decoding
			return Task.FromResult<ResolvedImageSource?>(new ResolvedImageSource(allocImg.GetSource()));
		}

	}

}