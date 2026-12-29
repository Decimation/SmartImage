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
using SmartImage.Lib.Engines.Upload;
using SmartImage.Lib.Engines.Upload.Base;
using SmartImage.Lib.Images.Alloc;
using SmartImage.Lib.Internal;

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
/// The kind of source is described by <see cref="AllocImageStream.Type"/>; an instance is never an
/// <see cref="AllocImageUrl"/> or <see cref="AllocImageFile"/>.
/// </remarks>
public sealed class SearchQuery : AllocImageStream, IEquatable<SearchQuery>, INotifyPropertyChanged, IUploadable, IAllocFromSource<SearchQuery>
{

	private new static readonly ILogger s_logger = AppSupport.Factory.CreateLogger(nameof(SearchQuery));

	[MNNW(true, nameof(Upload))]
	public bool IsUploaded => Upload != null && Url.IsValid(Upload.Url);

	[MN]
	public IUploadResult Upload
	{
		get;
		private set
		{
			if (SetField(ref field, value)) {
				OnPropertyChanged(nameof(IsUploaded));
			}
		}
	}

	/// <summary>
	/// Takes ownership of the data allocated by <paramref name="img"/>, which must not be disposed afterwards.
	/// </summary>
	private SearchQuery(AllocImageStream img) : base(img.Value, img.Type)
	{
		Name           = img.Name;
		LocalFilePath  = img.LocalFilePath;
		Source         = img.Source;
		Image          = img.Image;
		PerceptualHash = img.PerceptualHash;
		HashType       = img.HashType;
		CryptoHash     = img.CryptoHash;
	}

	private SearchQuery() : base(null, AllocImageType.Unknown) { }

	static SearchQuery() { }

	public static readonly SearchQuery Null = new();

	public new static async Task<SearchQuery> FromSourceAsync(object o, AllocOptions opt = AllocOptions.Default, CancellationToken t = default)
	{
		var ui = (AllocImageStream) await AllocImageStream.FromSourceAsync(o, opt, ct: t);

		var isValid = ui is { HasImage: true, HasSource: true };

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

		ue.Verify(this);

		if (IsUrl) {
			s_logger.LogTrace("Not uploading {Uni} {Val}", this, Value);
			Upload = new UploadResult(Value, Length);
		}
		else {
			Upload = await ue.UploadFileAsync(Value, ct);
		}

		return IsUploaded;
	}

	public override void Dispose()
	{
		s_logger.LogTrace($"Disposing {this}");
		base.Dispose();
	}

	public override string ToString()
	{
		return $"{base.ToString()}: {IsUploaded}";
	}

#region Equality members

	public bool Equals(SearchQuery other)
	{
		if (other is null)
			return false;

		if (ReferenceEquals(this, other))
			return true;

		return base.Equals(other) && Equals(Upload, other.Upload);
	}

	public override bool Equals(object obj)
	{
		return ReferenceEquals(this, obj) || (obj is SearchQuery other && Equals(other));
	}

	public override int GetHashCode()
	{
		return base.GetHashCode();
	}

	public static bool operator ==(SearchQuery left, SearchQuery right)
		=> Equals(left, right);

	public static bool operator !=(SearchQuery left, SearchQuery right)
		=> !Equals(left, right);

#endregion

}