// Read Stanton SmartImage.Lib ISearchConfigReceiver.cs
// 2023-01-13 @ 11:09 PM

namespace SmartImage.Lib.NetData.Model;

// TODO: use DI

public interface ISearchConfigReceiver
{

	ValueTask<bool> ApplyConfigAsync([NN] SearchConfig cfg, CancellationToken ct = default);

}