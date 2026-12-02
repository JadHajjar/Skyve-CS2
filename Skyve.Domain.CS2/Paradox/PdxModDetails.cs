using Extensions;

using PDX.SDK.Contracts.Service.Mods.Enums;
using PDX.SDK.Contracts.Service.Mods.Interfaces;

using Skyve.Domain.CS2.Utilities;
using Skyve.Domain.Enums;
using Skyve.Domain.Systems;

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Skyve.Domain.CS2.Paradox;

public class PdxModDetails : IInternalModDetails, IFullThumbnailObject
{
	public PdxModDetails()
	{
		Id = string.Empty;
		Name = string.Empty;
		Guid = string.Empty;
		Version = null;
		VersionName = string.Empty;
		Tags = [];
	}

	public PdxModDetails(IModDetails mod)
	{
		Id = mod.Id;
		Name = mod.DisplayName;
		Guid = mod.Name;
		ThumbnailUrl = mod.ThumbnailUrl;
		AuthorId = mod.Author;
		ShortDescription = mod.ShortDescription;
		Description = mod.LongDescription;
		ServerSize = (long)mod.Size;
		Version = mod.Version;
		VersionName = mod.UserModVersion.IfEmpty(mod.Version);
		SuggestedGameVersion = mod.RequiredGameVersion;
		Subscribers = mod.SubscriptionsTotal;
		HasVoted = mod.HasLiked ?? false;
		VoteCount = mod.RatingsTotal;
		IsRemoved = mod.State is ModState.Removed;
		IsInvalid = mod.State is ModState.Unknown;
		IsBanned = mod.State is not ModState.Published and not ModState.Publishing and not ModState.Removed and not ModState.Unknown;
		ForumLink = mod.ForumLinks?.FirstOrDefault();
		AccessLevel = mod.AccessControlLevelState switch { ModAccessControlLevelState.Unlisted => AccessLevel.Unlisted, ModAccessControlLevelState.Private => AccessLevel.Private, ModAccessControlLevelState.Hidden => AccessLevel.Hidden, _ => AccessLevel.Public };
		Tags = mod.Tags?.ToDictionary(x => x.Id, x => x.DisplayName) ?? [];
		Changelog = mod.Changelog?.ToArray(x => new ModChangelog(x)) ?? [];
		ServerTime = (mod.LatestModUpdate ?? Changelog.Max(x => x.ReleasedDate))?.ToUniversalTime() ?? default;
		Images = mod.Screenshots?.ToArray(x => new ParadoxScreenshot(x.Image, Id, mod.Version, false));
		Links = mod.ExternalLinks?.ToArray(x => new ParadoxLink(x));
		Collaborators = mod.Collaborators?.Where(x => !string.IsNullOrWhiteSpace(x?.Username)).ToArray(x => new PdxCollaborator(x));
		SystemTags = mod.SystemTags?.Where(x => x is not null).ToArray(x => new PdxSystemTag { Id = x.Id, DisplayName = x.DisplayName, Type = x.Type.ToString() });
		Disclosure = string.IsNullOrWhiteSpace(mod.Disclosure) ? null : mod.Disclosure;
		Timestamp = DateTime.Now;
	}

	public string Source { get; } = Defaults.WORKSHOP_SOURCE;
	public string Id { get; set; }
	public DateTime Timestamp { get; set; }
	public string Name { get; set; }
	public string Guid { get; set; }
	public DateTime ServerTime { get; set; }
	public string? ThumbnailUrl { get; set; }
	public string? AuthorId { get; set; }
	public string? ShortDescription { get; set; }
	public string? Description { get; set; }
	public long ServerSize { get; set; }
	public string? ForumLink { get; set; }
	public AccessLevel AccessLevel { get; set; }
	public string VersionName { get; set; }
	public string? Version { get; set; }
	public int Subscribers { get; set; }
	public bool IsCollection { get; set; }
	public int VoteCount { get; set; }
	public bool IsRemoved { get; set; }
	public bool IsIncompatible { get; set; }
	public bool IsBanned { get; set; }
	public bool IsInvalid { get; set; }
	public bool HasVoted { get; set; }
	public PdxModsRequirement[]? Requirements { get; set; }
	public PdxModsDlcRequirement[]? DlcRequirements { get; set; }
	public ModChangelog[]? Changelog { get; set; }
	public Dictionary<string, string> Tags { get; set; }
	public ParadoxScreenshot[]? Images { get; set; }
	public ParadoxLink[]? Links { get; set; }
	public PdxCollaborator[]? Collaborators { get; set; }
	public PdxSystemTag[]? SystemTags { get; set; }
	/// <summary>
	/// Plain text where the creator discloses e.g. AI use. Must be shown as plain text, never as markdown or HTML.
	/// </summary>
	public string? Disclosure { get; set; }
	public string? SuggestedGameVersion { get; set; }
	bool IPackage.IsLocal { get; }
	ILocalPackageData? IPackage.LocalData { get; }
	string? IPackageIdentity.Url => $"https://mods.paradoxplaza.com/mods/{Id}/Windows";
	bool IPackage.IsCodeMod => Tags.Any(x => x.Key == "Code Mod");
	bool IWorkshopInfo.IsCodeMod => Tags.Any(x => x.Key == "Code Mod");
	IUser? IWorkshopInfo.Author => string.IsNullOrWhiteSpace(AuthorId) ? null : new PdxUser(AuthorId!);
	IEnumerable<IModChangelog> IWorkshopInfo.Changelog => Changelog ?? [];
	IEnumerable<IThumbnailObject> IWorkshopInfo.Images => Images ?? [];
	IEnumerable<ILink> IWorkshopInfo.Links => Links ?? [];
	bool IWorkshopInfo.IsPartialInfo { get; }
	bool IPackage.IsBuiltIn { get; }
	public string? LatestVersion => Changelog?.LastOrDefault()?.VersionId ?? "1";
	IEnumerable<IPackageRequirement> IWorkshopInfo.Requirements
	{
		get
		{
			foreach (var item in Requirements ?? [])
			{
				yield return item;
			}

			foreach (var item in DlcRequirements ?? [])
			{
				yield return item;
			}
		}
	}

	bool IWorkshopInfo.HasComments()
	{
		return !string.IsNullOrWhiteSpace(ForumLink);
	}

	public bool GetThumbnail(IImageService imageService, out Bitmap? thumbnail, out string? thumbnailUrl)
	{
		thumbnailUrl = ThumbnailUrl;
		thumbnail = DomainUtils.GetThumbnail(imageService, null, ThumbnailUrl, Id.ToString(), Version ?? "");

		return true;
	}

	public bool GetFullThumbnail(IImageService imageService, out Bitmap? thumbnail, out string? thumbnailUrl)
	{
		thumbnailUrl = ThumbnailUrl;
		thumbnail = DomainUtils.GetThumbnail(imageService, null, ThumbnailUrl, Id.ToString(), Version ?? "", false);

		return true;
	}
	public override bool Equals(object? obj)
	{
		return obj is IPackageIdentity identity &&
			   Source == identity.Source &&
			   Id == identity.Id &&
			   Version == identity.Version;
	}

	public override int GetHashCode()
	{
		var hashCode = -781363793;
		hashCode = hashCode * -1521134295 + EqualityComparer<string>.Default.GetHashCode(Source);
		hashCode = hashCode * -1521134295 + EqualityComparer<string>.Default.GetHashCode(Id);
		hashCode = hashCode * -1521134295 + EqualityComparer<string?>.Default.GetHashCode(Version);
		return hashCode;
	}
}
