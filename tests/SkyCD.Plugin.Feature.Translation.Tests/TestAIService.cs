using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.ArtificialIntelligence;

namespace SkyCD.Plugin.Feature.Translation.Tests;

internal sealed class TestAIService(string id, string name, string destination,
    Func<string, string?, CancellationToken, Task<string>>? ask = null) : IArtificialIntelligenceService
{
    public string Id => id;
    public string Name => name;
    public string Model => id;
    public AIReasoningLevel Reasoning => AIReasoningLevel.None;
    public bool? IsThinking => null;
    public long ContextWindow => 0;
    public byte[] Icon { get; init; } = [];
    public string ProcessingDestination => destination;
    public IReadOnlyList<string> AttachmentMediaTypes => [];

    public async Task<AIResponse> AskAsync(string text, string? instructions = null, AttachedFile[]? files = null,
        CancellationToken cancellationToken = default) =>
        new(await ask!(text, instructions, cancellationToken));
}
