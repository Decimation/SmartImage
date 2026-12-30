// Author: Deci | Project: SmartImage.Lib | Name: AllocImage.cs
// Date: 2026/12/22 @ 15:12:33

using Microsoft.Extensions.Logging;
using Novus.Streams;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SmartImage.Lib.Hydrus.Data;
using SmartImage.Lib.Images.Model;
using SmartImage.Lib.Internal;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing.Imaging;
using System.Security.Cryptography;
using CoenM.ImageHash;
using Novus.FileTypes.Uni;
using SmartImage.Lib.NetData.Model;

namespace SmartImage.Lib.Images.Alloc;

public abstract class AllocImage : IFromSource<AllocImage>, IAllocImage, INotifyPropertyChanged, ILocalFile, IDisposable
{

	protected internal static readonly ILogger s_logger = AppSupport.Factory.CreateLogger(nameof(AllocImage));

	internal const AllocOptions Default = AllocOptions.Default | AllocOptions.AutoAllocImage | AllocOptions.AcquireAllocations;

	#region 

	/// <summary>
	/// Name of <see cref="Value"/>
	/// </summary>
	public virtual string Name { get; protected set; }

	public AllocImageType Type { get; }

	// public AllocSourceFlags Flags { get; protected set;}

	[JI]
	public string Value { get; }

	#endregion

	#region 

	[MN]
	public string LocalFilePath { get; protected set; }

	[MNNW(true, nameof(LocalFilePath))]
	public bool HasLocalFilePath => File.Exists(LocalFilePath);

	#endregion

	#region 

	public bool IsUrl => Type == AllocImageType.Url;

	public bool IsFile => Type == AllocImageType.File;

	public bool IsStream => Type == AllocImageType.Stream;

	public bool IsUnknown => Type == AllocImageType.Unknown;

	#endregion

#region

	[MN]
	[JI]
	public ImImage Image
	{
		get;
		protected set
		{
			if (SetField(ref field, value)) {
				OnPropertyChanged(nameof(IImage.ImageFormat));
				OnPropertyChanged(nameof(IImage.HasImage));
			}
		}
	}

	public IImageFormat ImageFormat => Image?.Metadata.DecodedImageFormat;

	[MNNW(true, nameof(ImageFormat), nameof(Image))]
	public bool HasImageFormat => ImageFormat != null;

	[MNNW(true, nameof(Image), nameof(ImageFormat))]
	public bool HasImage => Image != null;

#endregion

#region

	public ulong? PerceptualHash
	{
		get;
		protected set
		{
			if (SetField(ref field, value)) {
				OnPropertyChanged(nameof(IPerceptualHash.HasPerceptualHash));
			}
		}
	}

	[CBN]
	public byte[] CryptoHash
	{
		get;
		internal set => SetField(ref field, value);
	}

	[MNNW(true, nameof(CryptoHash))]
	public bool HasCryptoHash => CryptoHash != null;

	public HashType HashType { get; set; } = HashType.Sha256;

#endregion

#region

	public double? Similarity
	{
		get;
		set => SetField(ref field, value);
	}

#endregion

#region

	public byte[] Source
	{
		get;
		protected internal set
		{
			if (SetField(ref field, value)) {
				OnPropertyChanged(nameof(HasSource));
			}
		}
	}

	[MNNW(true, nameof(Source), nameof(IAllocImage.Length))]
	public bool HasSource => Source != null;

	public long? Length => Source?.Length;

#endregion

	protected internal AllocImage(string value, AllocImageType type)
	{
		Value = value;
		Type  = type;
	}

	public static bool IsValidSourceType([CBN] object o)
	{
		if (o == null) {
			return false;
		}

		bool isFile   = AllocImageFile.IsValidType(o, out var f);
		bool isUri    = AllocImageUrl.IsValidType(o, out var url);
		bool isStream = AllocImageStream.IsValidType(o, out Stream stream);

		bool ok = isFile || isUri || isStream;

		return ok;
	}

	/// <summary>
	/// Attempts to create the appropriate <see cref="AllocImage" /> for <paramref name="src" />.
	/// </summary>
	[MDR]
	public static async Task<AllocImage> FromSourceAsync(object src, AllocOptions opt = AllocImage.Default, CancellationToken ct = default)
	{
		AllocImage ui = null;

		if (src == null || (src is string { } sz && String.IsNullOrWhiteSpace(sz))) {
			goto ret;
		}

		try {

			if (AllocImageFile.IsValidType(src, out var fi)) {
				ui = new AllocImageFile(fi);
			}
			else if (AllocImageUrl.IsValidType(src, out var url2)) {
				ui = new AllocImageUrl(url2);
			}
			else if (AllocImageStream.IsValidType(src, out Stream stream)) {
				byte[] data = await stream.CopyToArrayAsync(ct);

				ui = new AllocImageStream($"<stream> {data.Length}", AllocImageType.Stream)
				{
					Source = data
				};

				if (opt.HasFlag(AllocOptions.AcquireAllocations)) {
					stream?.Dispose();
				}
			}
			else {
				goto ret;
			}

			if (opt.HasFlag(AllocOptions.AutoInit)) {
				bool allocOk = false;

				if (opt.HasFlag(AllocOptions.AutoAllocSource)) {
					allocOk = await ui.AllocSourceAsync(ct);
				}

				bool allocImgOk = allocOk;

				if (allocImgOk && opt.HasFlag(AllocOptions.AutoAllocImage)) {
					allocImgOk = await ui.AllocImageAsync(ct);
				}

				s_logger.LogTrace("[Source {Value}] | Alloc Src: {AllocSrcOk}, Alloc Img: {AllocImgOk}", src, allocOk, allocImgOk);

				if (opt.HasFlag(AllocOptions.AutoDisposeOnError) && (!allocOk || !allocImgOk)) {
					ui?.Dispose();
				}
			}

		}
		catch (Exception e) {
			// str?.Dispose();
			s_logger.LogError(e, "{Value}", src);
		}

	ret:
		return ui;
	}

#region

	public bool TryWriteOrGetFile([CBN] string fn = null)
	{
		if (!HasLocalFilePath) {
			LocalFilePath = WriteImageToFile(fn);
		}

		return HasLocalFilePath;
	}

	public bool TryDeleteFile()
	{
		if (HasLocalFilePath) {
			File.Delete(LocalFilePath);
			LocalFilePath = null;
		}

		return !HasLocalFilePath;
	}

	[MURV]
	[return: NN]
	public virtual string WriteImageToFile([CBN] string fn = null)
	{
		if (!HasImage) {
			throw new InvalidOperationException();
		}

		if (HasLocalFilePath) {
			return LocalFilePath;
		}

		fn ??= String.IsNullOrWhiteSpace(Name) ? Path.GetRandomFileName() : Name;

		fn = Path.ChangeExtension(fn, ImageFormat.FileExtensions.First());

		var path = Path.Combine(Path.GetTempPath(), fn);

		Image.Save(path);

		return path;
	}

#endregion

	#region 

	[MNNW(true, nameof(HasSource))]
	public virtual Stream GetSource()
	{
		if (!HasSource) {
			Debugger.Break();

			// throw new InvalidOperationException($"{nameof(Source)} not loaded");
			return Stream.Null;
		}

		return new MemoryStream(Source, 0, Source.Length, writable: false, publiclyVisible: true);

		// return MemMgr.GetStream(Name, Source);
	}


	public virtual Task<bool> AllocSourceAsync(CancellationToken ct = default)
	{

		if (HasSource && !HasCryptoHash) {
			CryptoHash = SHA256.HashData(Source);
		}

		return Task.FromResult(HasSource);
	}

	public virtual async Task<bool> AllocImageAsync(CancellationToken ct = default)
	{
		if (!HasImage) {

			try {
				var src = await AllocSourceAsync(ct);

				if (!src) {
					return false;
				}

				await using var stream = GetSource();

				Image = await ImImage.LoadAsync(stream, ct);

				CalculatePerceptualHash();
				CalculateCryptoHash();
			}
			catch (Exception exception) {
				s_logger.LogError(exception, "{Value} failed to allocate image", Value);
				return false;
			}

		}

		return HasImage;
	}

	#endregion

	public virtual bool CalculatePerceptualHash()
	{
		if (!PerceptualHash.HasValue) {
			using var hashStream = GetSource();
			PerceptualHash = HashExtensions.PHasher.Hash(hashStream); // TODO: THIS RE-ALLOCATES AN IMAGE INTERNALLY
		}

		return PerceptualHash.HasValue;
	}

	public virtual bool CalculateCryptoHash()
	{
		if (HasSource && !HasCryptoHash) {
			CryptoHash = HashType.HashData(Source);
		}

		return HasCryptoHash;
	}


	public virtual void Dispose()
	{
		GC.SuppressFinalize(this);
		Image?.Dispose();
	}

	public override string ToString()
	{
		return $"{Type} : {Value} {Length} bytes of type {(HasImageFormat ? ImageFormat.Name : "?")}";
	}

	#region 

	public event PropertyChangedEventHandler PropertyChanged;

	protected virtual void OnPropertyChanged([CMN] string propertyName = null)
	{
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
	}

	protected virtual bool SetField<T>(ref T field, T value, [CMN] string propertyName = null)
	{
		if (EqualityComparer<T>.Default.Equals(field, value))
			return false;

		field = value;
		OnPropertyChanged(propertyName);
		return true;
	}

	#endregion

}

/// <summary>
/// <seealso cref="UniSourceType"/>
/// </summary>
public enum AllocImageType
{

	Unknown = 0,

	/// <summary>
	/// <see cref="AllocImageFile"/>
	/// </summary>
	File,

	/// <summary>
	/// <see cref="AllocImageUrl"/>
	/// </summary>
	Url,

	/// <summary>
	/// <see cref="AllocImageStream"/>
	/// </summary>
	Stream

}