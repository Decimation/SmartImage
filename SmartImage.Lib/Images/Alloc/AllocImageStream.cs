// Author: Deci | Project: SmartImage.Lib | Name: AllocImage.cs
// Date: 2024/05/02 @ 10:05:55

// ReSharper disable InconsistentNaming

#pragma warning disable CS0168 // Variable is declared but never used

using CoenM.ImageHash;
using Microsoft.Extensions.Logging;
using Novus.FileTypes.Uni;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using System.ComponentModel;
using System.Diagnostics;
using System.Security.Cryptography;
using Novus.Streams;
using SmartImage.Lib.Hydrus.Data;
using SmartImage.Lib.Images.Model;
using SmartImage.Lib.Internal;
// ReSharper disable AsyncApostle.ConfigureAwaitHighlighting

namespace SmartImage.Lib.Images.Alloc;

/// <summary>
/// Represents an image dynamically loaded from a described source
/// <seealso cref="UniSource"/>
/// </summary>	
public class AllocImageStream : IAllocImage, IEquatable<AllocImageStream>, IAllocFromSource<IAllocImage>, ICryptoHash, ISourceValidator<Stream>
{

	private protected static readonly ILogger s_logger = AppSupport.Factory.CreateLogger(nameof(AllocImageStream));

	/// <summary>
	/// Name of <see cref="Value"/>
	/// </summary>
	public virtual string Name { get; protected set; }

	public AllocImageType Type { get; }

	// public AllocSourceFlags Flags { get; protected set;}

	[JI]
	public string Value { get; }

	[MN]
	public string LocalFilePath { get; protected set; }

	[MNNW(true, nameof(LocalFilePath))]
	public bool HasLocalFilePath => File.Exists(LocalFilePath);

	public bool IsUrl => Type == AllocImageType.Url;

	public bool IsFile => Type == AllocImageType.File;

	public bool IsStream => Type == AllocImageType.Stream;

	public bool IsUnknown => Type == AllocImageType.Unknown;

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
		protected set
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

	protected internal AllocImageStream(string value, AllocImageType type)
	{
		Value = value;
		Type  = type;
	}

#region

	[MNNW(true, nameof(HasSource))]
	public Stream GetSource()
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

	/// <summary>
	/// Attempts to create the appropriate <see cref="AllocImageStream" /> for <paramref name="src" />.
	/// </summary>
	[MDR]
	public static async Task<IAllocImage> FromSourceAsync(object src, AllocOptions opt = AllocImage.Default, CancellationToken ct = default)
	{
		AllocImageStream ui = null;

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
			else if (IsValidType(src, out Stream stream)) {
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

	public static bool IsValidType(object o, out Stream stream)
	{
		stream = o switch
		{
			MemoryStream ms => ms,
			Stream s        => s,
			_               => null
		};

		return stream is { CanRead: true };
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


	public virtual void Dispose()
	{
		GC.SuppressFinalize(this);
		Image?.Dispose();
	}

	public override string ToString()
	{
		return $"{Type} : {Value} {Length} bytes of type {(HasImageFormat ? ImageFormat.Name : "?")}";
	}

#region Equality members

	public bool Equals(AllocImageStream other)
	{
		if (other is null)
			return false;

		if (ReferenceEquals(this, other))
			return true;

		return Equals(Value, other.Value);
	}

	public override bool Equals(object obj)
	{
		return ReferenceEquals(this, obj) || obj is AllocImageStream other && Equals(other);
	}

	public override int GetHashCode()
	{
		return (Value != null ? Value.GetHashCode() : 0);
	}

	public static bool operator ==(AllocImageStream left, AllocImageStream right)
		=> Equals(left, right);

	public static bool operator !=(AllocImageStream left, AllocImageStream right)
		=> !Equals(left, right);

#endregion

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