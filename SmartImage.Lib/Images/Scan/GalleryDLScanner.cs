using CliWrap;
using SmartImage.Lib.Engines.Results;
using SmartImage.Lib.Images.Alloc;
using SmartImage.Lib.Utilities.Integration;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Threading.Channels;
// ReSharper disable InconsistentNaming

namespace SmartImage.Lib.Images.Scan;

public class GalleryDLScanner : ImageScanner
{

	public GalleryDLScanner() : base() { }

	public override IEnumerable<string> ParseImageUrls(string html, Url url)
	{
		return [];
	}

	protected override ValueTask<string> GetDocument(IAllocImage ai, CancellationToken ct = default)
	{
		return ValueTask.FromResult(String.Empty);
	}

	public override async Task<bool> ScanAsync<TAllocSource>(IScannableItem item, ChannelWriter<TAllocSource> cw, CancellationToken ct = default)
	{
		var ch = Channel.CreateUnbounded<Url>();

		var run = RunAsync(item.Url, ch, ct);
		
		while (await ch.Reader.WaitToReadAsync(ct)) {
			var res = await ch.Reader.ReadAsync(ct);

			if (res is null) {
				continue;
			}

			var resAi = await AllocImageStream.FromSourceAsync(res, ct: ct);

			if (resAi is { HasImage: true }) {
				var scn = TAllocSource.Parse(item, resAi);
				cw.TryWrite(scn);
			}
			else {
				resAi?.Dispose();
			}
		}
		
		cw.TryComplete();

		return await run;
	}

	public override Task<bool> ScanAsync(IScannableItem item, ChannelWriter<ScannedResultItem> cw, CancellationToken ct = default)
	{
		return ScanAsync<ScannedResultItem>(item, cw, ct);
	}

	public static async Task<CommandResult> RunAsync(Url cri, ChannelWriter<Url> cw, PipeTarget stdOut, PipeTarget stdErr, CancellationToken ct = default)
	{
		CommandResult cr = default;

		if (!BaseOSIntegration.Integration.IsGalleryDLInstalled) {
			goto ret;
		}

		// ReSharper disable once AssignNullToNotNullAttribute
		await cw.WaitToWriteAsync(ct);

		var cmd = Cli.Wrap(BaseOSIntegration.Integration.GalleryDLPath)
		             .WithArguments([$"-G", cri])
		             .WithValidation(CommandResultValidation.None)
		             .WithStandardOutputPipe(stdOut)
		             .WithStandardErrorPipe(stdErr);

		cr = await cmd.ExecuteAsync(ct);

		if (!cr.IsSuccess) {
			Debugger.Break();
		}

	ret:
		cw.TryComplete();

		return cr;


	}

	public static Task<CommandResult> RunAsync(Url cri, ChannelWriter<Url> cw, CancellationToken ct = default)
	{
		var sbErr = new StringBuilder();
		var sbOut = new StringBuilder();

		var stdOut = PipeTarget.ToDelegate(HandleLineAsync);
		var stdErr = PipeTarget.ToStringBuilder(sbErr);

		var errStr = sbErr.ToString().Split(Environment.NewLine);

		/*async Task HandleLineAsync(string s, CancellationToken token)
		{
			var uni = await AllocImage.FromSourceAsync(s, ct: token);

			// var uni = await ScannedResultItem.FromResult(s, new ScannedResultItem(cri, null), token);
			var b = cw.TryWrite(uni);

			if (uni != null) {
			}

			token.ThrowIfCancellationRequested();
		}*/

		return RunAsync(cri, cw, stdOut, stdErr, ct);

		Task HandleLineAsync(string s)
		{
			return cw.WriteAsync(s, ct).AsTask();
		}
	}

}