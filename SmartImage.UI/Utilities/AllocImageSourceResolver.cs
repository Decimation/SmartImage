// Author: Deci | Project: SmartImage.UI | Name: AllocImageSourceResolver.cs
// Date: 2026/12/30 @ 02:12:45

using AsyncImageLoader.Core.Pipeline;
using AsyncImageLoader.Core.Sources;

namespace SmartImage.UI.Utilities;

internal sealed class AllocImageSourceResolver : IImageSourceResolver
{

	public Task<ResolvedImageSource?> ResolveAsync(ImageLoadRequest request, CancellationToken ct)
	{
		var src = request.Source;

		if (src is null || !src.StartsWith(AllocImageLoader.ALLOC_SCHEME, StringComparison.Ordinal)) {
			// Not ours: let the next resolver / HTTP transport handle it
			return Task.FromResult<ResolvedImageSource?>(null);
		}

		if (!AllocImageLoader.s_registry.TryGetValue(src, out var weak) || !weak.TryGetTarget(out var allocImg) || !allocImg.HasSource) {
			AllocImageLoader.s_registry.TryRemove(src, out _);
			throw new InvalidOperationException($"{src} is no longer available");
		}
		
		// Non-copying MemoryStream over the existing buffer; the pipeline disposes it after decoding
		return Task.FromResult<ResolvedImageSource?>(new ResolvedImageSource(allocImg.GetSource()));
	}

}