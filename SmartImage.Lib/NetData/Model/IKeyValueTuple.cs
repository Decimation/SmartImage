// Author: Deci | Project: SmartImage.Lib | Name: IKeyValueTuple.cs
// Date: 2026/12/21 @ 02:12:17

namespace SmartImage.Lib.NetData.Model;

public interface IKeyValueTuple
{

	IEnumerable<(string Name, object Value)> ToKeyValues();

}