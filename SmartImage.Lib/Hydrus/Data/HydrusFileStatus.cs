// Author: Deci | Project: SmartImage.Lib | Name: HydrusFileStatus.cs
// Date: 2026/12/21 @ 12:12:10

namespace SmartImage.Lib.Hydrus.Data;

public enum HydrusFileStatus
{

	NotInDatabase     = 0,
	ImportSuccessful  = 1,
	AlreadyInDatabase = 2,
	PreviouslyDeleted = 3,
	FailedToImport    = 4,
	Vetoed            = 7,

}