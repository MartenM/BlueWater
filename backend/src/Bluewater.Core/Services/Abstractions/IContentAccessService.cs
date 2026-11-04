using Bluewater.Core.Services.Content;

namespace Bluewater.Core.Services.Abstractions;

/// <summary>Builds the view/edit access context for the current caller over a fresh content tree snapshot.</summary>
public interface IContentAccessService
{
    Task<ContentAccessContext> GetContextAsync();
}
