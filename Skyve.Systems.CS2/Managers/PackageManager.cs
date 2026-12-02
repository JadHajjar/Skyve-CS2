using Extensions;

using Skyve.Domain;
using Skyve.Domain.CS2.Utilities;
using Skyve.Domain.Enums;
using Skyve.Domain.Systems;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Skyve.Systems.CS2.Managers;
internal class PackageManager : IPackageManager
{
	private readonly Dictionary<string, IPackage> indexedPackages = [];
	private readonly Dictionary<string, List<IPackage>> indexedMods = [];
	private readonly List<IPackage> packages = [];

	private readonly IModLogicManager _modLogicManager;
	private readonly ISettings _settings;
	private readonly ILogger _logger;
	private readonly INotifier _notifier;
	private readonly ILocationService _locationManager;

	public PackageManager(IModLogicManager modLogicManager, ISettings settings, ILogger logger, INotifier notifier, ILocationService locationManager)
	{
		_modLogicManager = modLogicManager;
		_settings = settings;
		_logger = logger;
		_notifier = notifier;
		_locationManager = locationManager;
	}

	public IEnumerable<IPackage> Packages
	{
		get
		{
			var currentPackages = packages is null ? [] : new List<IPackage>(packages);

			if (_settings.UserSettings.HidePseudoMods)
			{
				foreach (var package in currentPackages)
				{
					if (package.IsBuiltIn || _modLogicManager.IsPseudoMod(package))
					{
						continue;
					}

					yield return package;
				}

				yield break;
			}

			foreach (var package in currentPackages)
			{
				if (package.IsBuiltIn)
				{
					continue;
				}

				yield return package;
			}
		}
	}

	public IEnumerable<IAsset> Assets
	{
		get
		{
			var currentPackages = packages is null ? [] : new List<IPackage>(packages);

			if (_settings.UserSettings.HidePseudoMods)
			{
				foreach (var package in currentPackages)
				{
					if (package.LocalData is null || _modLogicManager.IsPseudoMod(package))
					{
						continue;
					}

					foreach (var item in package.LocalData.Assets)
					{
						if (item.AssetType is not AssetType.SaveGame)
						{
							yield return item;
						}
					}
				}

				yield break;
			}

			foreach (var package in currentPackages)
			{
				if (package.LocalData is not null)
				{
					foreach (var item in package.LocalData.Assets)
					{
						if (item.AssetType is not AssetType.SaveGame)
						{
							yield return item;
						}
					}
				}
			}
		}
	}

	public IEnumerable<IAsset> SaveGames
	{
		get
		{
			var currentPackages = packages is null ? [] : new List<IPackage>(packages);

			foreach (var package in currentPackages)
			{
				if (package.LocalData is not null)
				{
					foreach (var item in package.LocalData.Assets)
					{
						if (item.AssetType is AssetType.SaveGame)
						{
							yield return item;
						}
					}
				}
			}
		}
	}

	public void AddPackage(IPackage package)
	{
		packages.Add(package);

		if (indexedPackages is not null)
		{
			indexedPackages[$"{package.Source}_{package.Id}"] = package;
		}

		if (package.IsCodeMod && package.LocalData is not null)
		{
			indexedMods.GetOrAdd(Path.GetFileName(package.LocalData.FilePath)).Add(package);
		}

		_notifier.OnInformationUpdated();
		_notifier.OnContentLoaded();
	}

	public void RemovePackage(IPackage package)
	{
		packages.Remove(package);

		// Other versions of the same mod share its key, the index then points to one of the remaining versions
		var key = $"{package.Source}_{package.Id}";

		if (indexedPackages.TryGetValue(key, out var indexedPackage) && indexedPackage == package)
		{
			var otherVersion = packages.Where(x => x.Source == package.Source && x.Id == package.Id).OrderBy(x => !x.IsLocal).FirstOrDefault();

			if (otherVersion is null)
			{
				indexedPackages.Remove(key);
			}
			else
			{
				indexedPackages[key] = otherVersion;
			}
		}

		if (package.IsCodeMod)
		{
			_modLogicManager.ModRemoved(package);
		}

		if (package.IsCodeMod && package.LocalData is not null)
		{
			indexedMods.GetOrAdd(Path.GetFileName(package.LocalData.FilePath)).Remove(package);
		}

		_notifier.OnContentLoaded();
		_notifier.OnWorkshopInfoUpdated();

		if (package.LocalData is not null)
		{
			DeleteAll(package.LocalData.Folder);
		}
	}

	public ILocalPackageData? GetPackageById(IPackageIdentity identity)
	{
		if (identity is ILocalPackageIdentity localPackageIdentity)
		{
			var folder = _locationManager.ToLocalPath(localPackageIdentity.Folder);
			var matchedPackage = Packages.FirstOrDefault(x => x.LocalData?.Folder == folder);

			if (matchedPackage is not null)
			{
				return matchedPackage?.LocalData;
			}
		}

		if (indexedPackages?.TryGetValue($"{identity.Source}_{identity.Id}", out var package) ?? false)
		{
			return package?.LocalData;
		}

		return null;
	}

	public ILocalPackageData? GetPackageByFolder(string folder)
	{
		return Packages.FirstOrDefault(x => x.LocalData?.Folder.PathEquals(folder) ?? false)?.LocalData;
	}

	public void SetPackages(List<IPackage> content)
	{
		packages.Clear();
		packages.AddRange(content);

		indexedPackages.Clear();
		indexedPackages.AddRange(content
			.OrderBy(x => !x.IsLocal)
			.GroupBy(x => $"{x.Source}_{x.Id}")
			.ToDictionary(x => x.Key, x => x.First()));

		indexedMods.Clear();
		indexedMods.AddRange(content
			.Where(x => x.IsCodeMod && x.LocalData is not null)
			.GroupBy(x => Path.GetFileName(x.LocalData!.FilePath))
			.ToDictionary(x => x.Key, x => x.ToList())!);
	}

	//public void DeleteAll(IEnumerable<ulong> ids)
	//{
	//	foreach (var id in ids.ToList())
	//	{
	//		DeleteAll(CrossIO.Combine(_locationManager.WorkshopContentPath, id.ToString()));
	//	}
	//}

	public void DeleteAll(string folder)
	{
		var package = Packages.FirstOrDefault(x => x.LocalData?.Folder.PathEquals(folder) ?? false);

		if (package != null)
		{
			RemovePackage(package);
		}

		//PackageWatcher.Pause();
		try
		{
			CrossIO.DeleteFolder(folder);
		}
		catch (Exception ex)
		{
			_logger.Exception(ex, memberName: $"Failed to delete the folder '{folder}'");
		}

		//PackageWatcher.Resume();
	}

	public void MoveToLocalFolder(IPackage item)
	{
		throw new NotImplementedException();
		//if (item is Asset asset)
		//{
		//	CrossIO.CopyFile(asset.FilePath, CrossIO.Combine(_locationManager.AssetsPath, Path.GetFileName(asset.FilePath)), true);
		//	return;
		//}

		//if (item.GetLocalPackage()?.Assets?.Any() ?? false)
		//{
		//	var target = new DirectoryInfo(CrossIO.Combine(_locationManager.AssetsPath, Path.GetFileName(item.Folder)));

		//	new DirectoryInfo(item.Folder).CopyAll(target, x => Path.GetExtension(x).Equals(".crp", StringComparison.CurrentCultureIgnoreCase));

		//	target.RemoveEmptyFolders();
		//}

		//if (item.GetLocalPackage()?.Mod is not null)
		//{
		//	var target = new DirectoryInfo(CrossIO.Combine(_locationManager.ModsPath, Path.GetFileName(item.Folder)));

		//	new DirectoryInfo(item.Folder).CopyAll(target, x => !Path.GetExtension(x).Equals(".crp", StringComparison.CurrentCultureIgnoreCase));

		//	target.RemoveEmptyFolders();
		//}
	}

	public List<ILocalPackageData> GetModsByName(string modName)
	{
		if (indexedMods?.TryGetValue(modName, out var mods) == true)
		{
			return mods.SelectWhereNotNull(x => x.LocalData).ToList()!;
		}

		return [];
	}
}
