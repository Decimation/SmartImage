// Author: Deci | Project: SmartImage.Lib | Name: INamedEnumOption.cs
// Date: 2026/02/21 @ 15:02:28

namespace SmartImage.Lib.NetData.Model;

public interface IName
{

	string Name { get; }

}

public interface INamedEnumOption<out TEnum> : IName where TEnum : Enum
{

	TEnum Option { get; }

}