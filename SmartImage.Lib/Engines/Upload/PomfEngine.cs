using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using Flurl.Http;
using SmartImage.Lib.Engines.Upload.Base;
using SmartImage.Lib.NetData.Utilities;

namespace SmartImage.Lib.Engines.Upload;

[Obsolete]
[RequiresUnreferencedCode("Client with serialization")]
public sealed class PomfEngine : BaseUploadEngine
{

	public override UploadEngineOption Option => UploadEngineOption.Pomf;

	public PomfEngine() : base("https://pomf.lain.la/upload.php") { }

	public override long? MaxLength => 1_000_000_000;

	public override async Task<IUploadResult> UploadFileAsync(string file, CancellationToken ct = default)
	{
		using var response = await Client.Request(Url).PostMultipartAsync(mp =>
		{
			//
			mp.AddFile("files[]", file);
		}, cancellationToken: ct);

		if (response == null) {
			Debugger.Break();

			return null;
		}

		var ur = await ProcessResponseAsync(response, ct);

		return ur;
	}

	public override async Task<IUploadResult> ProcessResponseAsync(IFlurlResponse response, CancellationToken ct = default)
	{
		// var pr = await response.GetJsonAsync<PomfResult>();
		var sz = await response.GetStringAsync();
		
		var pr    = JsonSerializer.Deserialize<PomfResult>(sz, HttpDataUtilities.DefaultSerializerOptions);
		var file0 = pr.Files[0];

		return new UploadResult(file0.Url, file0.Length);
	}

}

public sealed class PomfResult
{

	public bool Success { get; set; }

	public PomfFileResult[] Files { get; set; }

}

public sealed class PomfFileResult : UploadResult
{

	public string Hash { get; set; }

	public string Name { get; set; }

}