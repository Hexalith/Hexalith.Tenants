using System.Globalization;
using System.Net;
using System.Net.Http.Headers;

using Hexalith.EventStore.Contracts.Identity;
using Hexalith.EventStore.Contracts.Queries;
using Hexalith.Tenants.Contracts.Commands;
using Hexalith.Tenants.Contracts.Enums;
using Hexalith.Tenants.Server.Projections;
using Hexalith.Tenants.Contracts.Projections;
using Hexalith.Tenants.Contracts.Queries;
using Hexalith.Tenants.Contracts.Events;
using Hexalith.Tenants.UI.Services.Gateways;

using Shouldly;

namespace Hexalith.Tenants.IntegrationTests.Fixtures;

/// <summary>Command-seeded, isolated state shared by the live REST and UI qualifications.</summary>
/// <param name="TenantId">The isolated tenant.</param>
/// <param name="TargetUserId">The isolated member.</param>
/// <param name="Token">The validated caller's access token, retained only inside the test process.</param>
/// <param name="Persisted">The confirmed persisted projection.</param>
internal sealed record AuthenticatedRouteState(string TenantId, string TargetUserId, string Token, TenantReadModel Persisted)
{
    internal const string CallerId = "11111111-1111-1111-1111-111111111111";

    /// <summary>Maximum number of tenant index pages admitted when building a live corpus read token.</summary>
    internal const int MaxCorpusPages = 10;

    /// <summary>Maximum number of distinct tenant identifiers admitted into a live corpus read token.</summary>
    internal const int MaxCorpusTenants = 100;

    /// <summary>Maximum encoded character length admitted for a minted live corpus read JWT.</summary>
    internal const int MaxEncodedTokenLength = 8_192;

    /// <summary>Gets the committed sequence, event type and target for the isolated audit prefix.</summary>
    internal IReadOnlyList<(long Sequence, string EventType, string Target)> SeededAuditEvents { get; init; } = [];

    /// <summary>Generates an isolated ID sorting after the populated-page cursor control.</summary>
    internal static string NewTenantId() => $"zz-live-routes-{Guid.NewGuid():N}";

    /// <summary>Creates a new isolated tenant through the command gateway.</summary>
    internal static Task<AuthenticatedRouteState> CreateAsync(HttpClient commandApi, CancellationToken cancellationToken)
        => CreateAsync(commandApi, NewTenantId(), cancellationToken);

    /// <summary>Creates state only through the command gateway and reads its persisted end state.</summary>
    internal static async Task<AuthenticatedRouteState> CreateAsync(HttpClient commandApi, string tenantId, CancellationToken cancellationToken)
    {
        string token = AspireTopologyTests.CreateDemoJwt(tenantId);
        string commandToken = AspireTopologyFixture.IsSourceCatalogProfile
            ? AspireTopologyTests.CreateDemoJwt() : token;
        string target = $"live-member-{Guid.NewGuid():N}";
        // The source catalog fixture already verified its owner-bound bootstrap.
        // A human-scoped repeat is forbidden by the current catalog authority.
        if (!AspireTopologyFixture.IsSourceCatalogProfile)
        {
            var bootstrap = await AspireTopologyTests.SubmitAndWaitForTerminalStatusAsync(
                commandApi,
                AspireTopologyTests.CreateCommand("global-administrators", "global-administrators", nameof(BootstrapGlobalAdmin), new BootstrapGlobalAdmin(CallerId)),
                commandToken, cancellationToken, allowAlreadyBootstrappedConflict: true);
            (bootstrap.Status == "Completed" || bootstrap.RejectionEventType == "GlobalAdminAlreadyBootstrappedRejection").ShouldBeTrue();
        }
        TestContext.Current.TestOutputHelper?.WriteLine("Live route seed: bootstrap checked.");

        var createRequest = AspireTopologyTests.CreateCommand("tenants", tenantId, nameof(CreateTenant), new CreateTenant(tenantId, "Live authenticated routes", "Command-seeded route qualification"));
        var created = await AspireTopologyTests.SubmitAndWaitForTerminalStatusAsync(
            commandApi,
            createRequest,
            commandToken, cancellationToken);
        created.Status.ShouldBe("Completed");
        TestContext.Current.TestOutputHelper?.WriteLine("Live route seed: tenant creation completed.");
        created.CommittedEventSequence.ShouldNotBeNull();
        created.EventCount.ShouldBe(1);
        List<(long Sequence, string EventType, string Target)> auditEvents =
            [(created.CommittedEventSequence.Value, nameof(TenantCreated), tenantId)];
        await AspireTopologyTests.WaitForPersistedTenantAsync(tenantId,
            TenantProjectionVersionFormat.SequencePrefix + created.CommittedEventSequence.Value.ToString(CultureInfo.InvariantCulture), cancellationToken);
        long? finalSequence = null;
        foreach ((string userId, TenantRole role) in new[] { (CallerId, TenantRole.TenantOwner), (target, TenantRole.TenantReader) })
        {
            var addRequest = AspireTopologyTests.CreateCommand("tenants", tenantId, nameof(AddUserToTenant), new AddUserToTenant(tenantId, userId, role));
            var added = await AspireTopologyTests.SubmitAndWaitForTerminalStatusAsync(
                commandApi,
                addRequest,
                commandToken, cancellationToken);
            added.Status.ShouldBe("Completed");
            TestContext.Current.TestOutputHelper?.WriteLine("Live route seed: member command completed.");
            finalSequence = added.CommittedEventSequence;
            finalSequence.ShouldNotBeNull();
            added.EventCount.ShouldBe(1);
            auditEvents.Add((finalSequence.Value, nameof(UserAddedToTenant), userId));
            await AspireTopologyTests.WaitForPersistedTenantAsync(tenantId,
                TenantProjectionVersionFormat.SequencePrefix + finalSequence.Value.ToString(CultureInfo.InvariantCulture), cancellationToken);
        }

        finalSequence.ShouldNotBeNull();
        string expectedVersion = TenantProjectionVersionFormat.SequencePrefix + finalSequence.Value.ToString(CultureInfo.InvariantCulture);
        TenantReadModel persisted = await AspireTopologyTests.WaitForPersistedTenantAsync(tenantId, expectedVersion, cancellationToken);
        TestContext.Current.TestOutputHelper?.WriteLine("Live route seed: final projection version persisted.");
        persisted.Members.Count.ShouldBe(2);
        persisted.Members[CallerId].ShouldBe(TenantRole.TenantOwner);
        persisted.Members[target].ShouldBe(TenantRole.TenantReader);
        persisted.ProjectedAt.ShouldNotBeNull();
        persisted.ProjectionVersion.ShouldNotBeNullOrWhiteSpace();
        auditEvents.Select(static item => item.Sequence).ShouldBe([1L, 2L, 3L]);
        auditEvents.Select(static item => item.Sequence).Distinct().Count().ShouldBe(3);
        return new(tenantId, target, token, persisted) { SeededAuditEvents = auditEvents };
    }

    /// <summary>Creates a production-client transport without mutating the fixture's shared headers.</summary>
    internal HttpClient CreateClient(HttpClient shared, Action<EntityTagHeaderValue?>? observeETag = null)
        => AspireTopologyTests.CreateIsolatedTenantsApiClient(shared, Token, observeETag ?? (_ => { }));

    /// <summary>Grants detail reads for exactly the complete, already-qualified isolated list corpus.</summary>
    internal async Task<string> CreateCorpusReadTokenAsync(HttpClient shared, CancellationToken cancellationToken)
        => (await ReadCorpusAsync(shared, null, cancellationToken)).Token;

    /// <summary>Reports a bounded count only for a complete single page containing exactly this topology's seeds.</summary>
    internal async Task<(string Token, int SinglePageSeedCount)> ReadCorpusAsync(
        HttpClient shared, string? httpRouteSeedId, CancellationToken cancellationToken)
    {
        using HttpClient http = AspireTopologyTests.CreateIsolatedTenantsApiClient(shared,
            AspireTopologyTests.CreateDemoJwt(), _ => { });
        var client = new TenantsRestQueryClient(http);
        return await ReadCorpusAsync((query, token) => client.ListTenantsAsync(query, null, token), httpRouteSeedId, cancellationToken);
    }

    /// <summary>Validates every typed index page before issuing any exact corpus grants.</summary>
    internal async Task<string> CreateCorpusReadTokenAsync(
        Func<ListTenantsQuery, CancellationToken, Task<TenantsRestQueryResponse<PaginatedResult<TenantSummary>>>> readPage,
        CancellationToken cancellationToken)
        => (await ReadCorpusAsync(readPage, null, cancellationToken)).Token;

    /// <summary>Derives admission evidence from the same authorized reads used to issue the token.</summary>
    internal async Task<(string Token, int SinglePageSeedCount)> ReadCorpusAsync(
        Func<ListTenantsQuery, CancellationToken, Task<TenantsRestQueryResponse<PaginatedResult<TenantSummary>>>> readPage,
        string? httpRouteSeedId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(readPage);
        const string refusal = "Live corpus read credentials require a complete valid index containing the current seed.";
        var exactIds = new HashSet<string>(StringComparer.Ordinal);
        var cursors = new HashSet<string>(StringComparer.Ordinal);
        bool currentSeedFound = false;
        int pageCount = 0;
        int rowCount = 0;
        string? cursor = null;
        do
        {
            cancellationToken.ThrowIfCancellationRequested();
            var response = await readPage(new ListTenantsQuery { Cursor = cursor, PageSize = 100 }, cancellationToken)
                .WaitAsync(cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            pageCount++;
            if (response is null || response.FailureKind != TenantsRestQueryFailureKind.None
                || response.StatusCode != (int)HttpStatusCode.OK || response.Payload is not { } page
                || page.Items is null || page.Items.Count > 100 || (page.HasMore && page.Items.Count == 0))
            {
                throw new InvalidOperationException(refusal);
            }

            DateTimeOffset now = DateTimeOffset.UtcNow;
            if (response.Metadata is not { } metadata
                || metadata.Provenance != QueryResponseProvenance.ProjectionBacked
                || metadata.Lifecycle != ProjectionLifecycleState.Current
                || string.IsNullOrWhiteSpace(metadata.ETag) || metadata.IsStale != false || metadata.IsDegraded == true
                || metadata.ServedAt is not { } servedAt || servedAt < now.AddMinutes(-5) || servedAt > now.AddSeconds(5))
            {
                throw new InvalidOperationException(refusal);
            }

            rowCount += page.Items.Count;
            foreach (TenantSummary item in page.Items)
            {
                if (item is null || !TenantCanonicalizer.TryCanonicalize(item.TenantId, out string canonical)
                    || !string.Equals(item.TenantId, canonical, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException(refusal);
                }

                exactIds.Add(item.TenantId);
                if (exactIds.Count > MaxCorpusTenants)
                {
                    throw new InvalidOperationException(refusal);
                }

                if (string.Equals(item.TenantId, TenantId, StringComparison.Ordinal))
                {
                    if (!string.Equals(item.Name, Persisted.Name, StringComparison.Ordinal) || item.Status != Persisted.Status)
                    {
                        throw new InvalidOperationException(refusal);
                    }

                    currentSeedFound = true;
                }
            }

            if (page.HasMore)
            {
                if (pageCount >= MaxCorpusPages
                    || string.IsNullOrWhiteSpace(page.Cursor)
                    || !cursors.Add(page.Cursor))
                {
                    throw new InvalidOperationException(refusal);
                }

                cursor = page.Cursor;
            }
            else
            {
                if (page.Cursor is not null)
                {
                    throw new InvalidOperationException(refusal);
                }

                cursor = null;
            }
        }
        while (cursor is not null);

        cancellationToken.ThrowIfCancellationRequested();
        if (exactIds.Count == 0 || !currentSeedFound)
        {
            throw new InvalidOperationException(refusal);
        }

        string corpusToken = AspireTopologyTests.CreateDemoJwt(exactIds, readOnly: true);
        if (corpusToken.Length > MaxEncodedTokenLength)
        {
            throw new InvalidOperationException(refusal);
        }

        bool seedsOnly = httpRouteSeedId is null
            ? exactIds.Count == 1
            : exactIds.Count == 2 && httpRouteSeedId != TenantId && exactIds.Contains(httpRouteSeedId);
        return (corpusToken, pageCount == 1 && rowCount == exactIds.Count && seedsOnly ? rowCount : 0);
    }

    /// <summary>Waits for the real list index and returns the page cursor containing the seeded tenant.</summary>
    internal async Task<string?> WaitForListPageAsync(HttpClient shared, int pageSize, CancellationToken cancellationToken, Action? observePaging = null)
    {
        using HttpClient http = CreateClient(shared);
        var client = new TenantsRestQueryClient(http);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromMinutes(1));
        while (true)
        {
            string? cursor = null;
            do
            {
                var response = await client.ListTenantsAsync(new ListTenantsQuery { Cursor = cursor, PageSize = pageSize }, null, timeout.Token);
                if (response.FailureKind != TenantsRestQueryFailureKind.None)
                    TestContext.Current.TestOutputHelper?.WriteLine($"Live projection page failed: Kind={response.FailureKind}, HTTP={response.StatusCode}.");
                response.FailureKind.ShouldBe(TenantsRestQueryFailureKind.None);
                var page = response.Payload.ShouldNotBeNull();
                if (cursor is not null || page.HasMore || page.Cursor is not null)
                {
                    observePaging?.Invoke();
                }
                int seedIndex = page.Items.ToList().FindIndex(item => item.TenantId == TenantId && item.Name == Persisted.Name && item.Status == Persisted.Status);
                if (seedIndex >= 0)
                {
                    TestContext.Current.TestOutputHelper?.WriteLine($"Live list page: PageSize={pageSize}, Rows={page.Items.Count}, SeedIndex={seedIndex}, RequestCursorPresent={cursor is not null}.");
                    return cursor;
                }

                if (page.HasMore)
                {
                    page.Cursor.ShouldNotBeNullOrWhiteSpace();
                }

                cursor = page.HasMore ? page.Cursor : null;
            }
            while (cursor is not null);

            await Task.Delay(TimeSpan.FromMilliseconds(250), timeout.Token);
        }
    }

    /// <summary>Finds the actual caller-membership page containing this seed without assuming page one.</summary>
    internal async Task<string?> WaitForCallerMembershipPageAsync(HttpClient shared, int pageSize, CancellationToken cancellationToken, Action? observePaging = null)
    {
        using HttpClient http = CreateClient(shared);
        var client = new TenantsRestQueryClient(http);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromMinutes(1));
        while (true)
        {
            string? cursor = null;
            do
            {
                var response = await client.GetUserTenantsAsync(new GetUserTenantsQuery { UserId = CallerId, Cursor = cursor, PageSize = pageSize }, null, timeout.Token);
                if (response.FailureKind != TenantsRestQueryFailureKind.None)
                    TestContext.Current.TestOutputHelper?.WriteLine($"Live projection page failed: Kind={response.FailureKind}, HTTP={response.StatusCode}.");
                response.FailureKind.ShouldBe(TenantsRestQueryFailureKind.None);
                var page = response.Payload.ShouldNotBeNull();
                if (cursor is not null || page.HasMore || page.Cursor is not null)
                {
                    observePaging?.Invoke();
                }
                if (page.Items.Any(item => item.TenantId == TenantId && item.Name == Persisted.Name && item.Role == Persisted.Members[CallerId]))
                {
                    return cursor;
                }

                if (page.HasMore)
                {
                    page.Cursor.ShouldNotBeNullOrWhiteSpace();
                }

                cursor = page.HasMore ? page.Cursor : null;
            }
            while (cursor is not null);

            await Task.Delay(TimeSpan.FromMilliseconds(250), timeout.Token);
        }
    }

    /// <summary>Omits caller credentials and literal scope from incidental diagnostic output.</summary>
    public override string ToString() => nameof(AuthenticatedRouteState);
}
