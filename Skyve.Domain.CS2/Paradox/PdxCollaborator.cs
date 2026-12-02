using PDX.SDK.Contracts.Service.Mods.Models;

namespace Skyve.Domain.CS2.Paradox;

/// <summary>
/// A creator credited on a mod, with the title of their contribution (e.g. Co-owner, Maintainer, Translator).
/// </summary>
public class PdxCollaborator
{
	public string Username { get; set; } = string.Empty;
	public string? Title { get; set; }
	public string? AvatarUrl { get; set; }

	public PdxCollaborator() { }

	public PdxCollaborator(Collaborator collaborator)
	{
		Username = collaborator.Username;
		Title = collaborator.Title;
		AvatarUrl = collaborator.Avatar?.Url;
	}

	public PdxUser ToUser()
	{
		return new PdxUser(Username) { AvatarUrl = AvatarUrl };
	}
}

/// <summary>
/// A system tag of a mod, e.g. an AI disclosure tag.
/// </summary>
public class PdxSystemTag
{
	public string Id { get; set; } = string.Empty;
	public string? DisplayName { get; set; }
	public string? Type { get; set; }
}
