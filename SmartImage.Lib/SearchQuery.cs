// ReSharper disable RedundantUsingDirective.Global


#region Global usings

global using MN = System.Diagnostics.CodeAnalysis.MaybeNullAttribute;
global using NNW = System.Diagnostics.CodeAnalysis.NotNullWhenAttribute;
global using NN = System.Diagnostics.CodeAnalysis.NotNullAttribute;
global using NN2 = JetBrains.Annotations.NotNullAttribute;
global using MNNW = System.Diagnostics.CodeAnalysis.MemberNotNullWhenAttribute;
global using MNN = System.Diagnostics.CodeAnalysis.MemberNotNullAttribute;
global using CMN = System.Runtime.CompilerServices.CallerMemberNameAttribute;
global using JPN = System.Text.Json.Serialization.JsonPropertyNameAttribute;
global using JI = System.Text.Json.Serialization.JsonIgnoreAttribute;
global using ICBN = JetBrains.Annotations.ItemCanBeNullAttribute;
global using Url = Flurl.Url;
global using USI = JetBrains.Annotations.UsedImplicitlyAttribute;
global using CAE = System.Runtime.CompilerServices.CallerArgumentExpressionAttribute;
global using ImImage = SixLabors.ImageSharp.Image;
global using CBN = JetBrains.Annotations.CanBeNullAttribute;
global using INN = JetBrains.Annotations.ItemNotNullAttribute;
global using MURV = JetBrains.Annotations.MustUseReturnValueAttribute;
global using MDR = JetBrains.Annotations.MustDisposeResourceAttribute;
global using CA = JetBrains.Annotations.ContractAnnotationAttribute;

#endregion

#region Usings

using SmartImage.Shared;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using SixLabors.ImageSharp.Formats;
using SmartImage.Lib.Engines.Upload;
using SmartImage.Lib.Engines.Upload.Base;
using SmartImage.Lib.Hydrus.Data;
using SmartImage.Lib.Images.Alloc;
using SmartImage.Lib.Images.Model;
using SmartImage.Lib.Internal;
using AI = SmartImage.Lib.Images.Alloc.AllocImage;

#endregion

#region Friend assemblies

[assembly: InternalsVisibleTo(ProjectConstants.PROJ_SMARTIMAGE)]
[assembly: InternalsVisibleTo(ProjectConstants.PROJ_SMARTIMAGE_UI)]
[assembly: InternalsVisibleTo(ProjectConstants.PROJ_SMARTIMAGE_RDX)]
[assembly: InternalsVisibleTo(ProjectConstants.PROJ_SMARTIMAGE_LIB_UNITTEST)]

#endregion

namespace SmartImage.Lib;

/// <summary>
/// An allocated image which can be uploaded and searched.
/// </summary>
/// <remarks>
/// The underlying image is <see cref="AllocImage"/>, which is owned by this instance; the <see cref="IAllocImage"/>
/// members forward to it.
/// </remarks>
public sealed class SearchQuery : /*IAllocImageView<AllocImage>,*/
	IAllocImageView<AllocImage>, IEquatable<SearchQuery>, INotifyPropertyChanged, IUploadable, IAllocFromSource<SearchQuery>, ICryptoHash, IPerceptualHash,
	IDisposable
{

	private static readonly ILogger s_logger = AppSupport.Factory.CreateLogger(nameof(SearchQuery));

	[MNNW(true, nameof(Upload))]
	public bool IsUploaded => Upload != null && Url.IsValid(Upload.Url);

	[MN]
	public IUploadResult Upload
	{
		get;
		private set
		{
			if (!Equals(field, value)) {
				field = value;
				OnPropertyChanged();
				OnPropertyChanged(nameof(IsUploaded));
			}
		}
	}

	/// <summary>
	/// The image being searched. Never empty; <see cref="Null"/> holds an image of type <see cref="AllocImageType.Unknown"/>.
	/// </summary>
	public AllocImage AllocImage { get; }


	/// <summary>
	/// Takes ownership of <paramref name="img"/>, which is disposed with this instance.
	/// </summary>
	private SearchQuery(AllocImage img)
	{
		AllocImage = img;

		if (img is INotifyPropertyChanged inf) {
			inf.PropertyChanged += (_, e) => OnPropertyChanged(e.PropertyName);

		}
	}

	private SearchQuery() : this(new AllocImageStream(null, AllocImageType.Unknown)) { }

	static SearchQuery() { }

	public static readonly SearchQuery Null = new();

	public static async Task<SearchQuery> FromSourceAsync(object o, AllocOptions opt = AllocImage.Default, CancellationToken t = default)
	{
		var ui = await AI.FromSourceAsync(o, opt, ct: t);

		var isValid = ui is { HasImage: true, HasSource: true } ais;

		if (isValid) {
			return new SearchQuery(ui);
		}

		ui?.Dispose();
		return Null;
	}

	public async ValueTask<bool> TryUploadAsync(IUploadEngine ue = null, CancellationToken ct = default)
	{
		// todo: make IUploadEngine accept an IUploadable and move this func there

		if (IsUploaded) {
			return true;
		}

		ue ??= BaseUploadEngine.GetUploadEngine(SearchConfig.UE_DEFAULT); //todo

		ue.Verify(AllocImage);

		if (AllocImage is AllocImageUrl {IsUrl: true} a) {
			s_logger.LogTrace("Not uploading {Uni} {Val}", a, a.Value);
			Upload = new UploadResult(a.Value, a.Length);
		}
		else {
			Upload = await ue.UploadFileAsync(AllocImage.Value, ct);
		}

		return IsUploaded;
	}

	public void Dispose()
	{
		s_logger.LogTrace($"Disposing {this}");
		AllocImage.Dispose();
	}

	public override string ToString()
	{
		return $"{AllocImage}: {IsUploaded}";
	}

#region Equality members

	public bool Equals(SearchQuery other)
	{
		if (other is null)
			return false;

		if (ReferenceEquals(this, other))
			return true;

		return AllocImage.Equals(other.AllocImage) && Equals(Upload, other.Upload);
	}

	public override bool Equals(object obj)
	{
		return ReferenceEquals(this, obj) || (obj is SearchQuery other && Equals(other));
	}

	public override int GetHashCode()
	{
		return AllocImage.GetHashCode();
	}

	public static bool operator ==(SearchQuery left, SearchQuery right)
		=> Equals(left, right);

	public static bool operator !=(SearchQuery left, SearchQuery right)
		=> !Equals(left, right);

#endregion

	public event PropertyChangedEventHandler PropertyChanged;

	private void OnPropertyChanged([CMN] string propertyName = null)
	{
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
	}

	public byte[] CryptoHash => AllocImage.CryptoHash;

	public bool HasCryptoHash => AllocImage.HasCryptoHash;

	public HashType HashType => AllocImage.HashType;

	public ulong? PerceptualHash => AllocImage.PerceptualHash;

}