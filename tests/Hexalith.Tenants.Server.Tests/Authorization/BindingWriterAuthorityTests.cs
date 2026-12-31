using Hexalith.EventStore.Client.Streams;
using Hexalith.EventStore.Contracts.Streams;
using Hexalith.Tenants.Authorization;
using Hexalith.Tenants.Contracts.Enums;
using Hexalith.Tenants.Server.Tests.Queries;
using Hexalith.Tenants.Server.Tests.Support;

using NSubstitute;
using Shouldly;

namespace Hexalith.Tenants.Server.Tests.Authorization;

public sealed class BindingWriterAuthorityTests
{
    [Theory]
    [InlineData("metadata")]
    [InlineData("payload")]
    [InlineData("zero")]
    [InlineData("duplicate")]
    [InlineData("role")]
    [InlineData("removed")]
    [InlineData("disabled")]
    [InlineData("operator")]
    [InlineData("tenant-gap")]
    [InlineData("global-gap")]
    [InlineData("regression")]
    [InlineData("stale")]
    [InlineData("expiry")]
    public async Task RechecksBothSourcesAfterSuccess(string change)
    {
        var tenant = TenantReadAuthorityQueryHandlerTests.Source(TenantRole.TenantOwner);
        var global = GlobalAdministratorSourceFixture.Source();
        var reader = Substitute.For<IAuthoritativeEventStreamReader>();
        var metadata = Substitute.For<INativeSourceMetadataReader>();
        var authority = new BindingWriterAuthority(reader, metadata, TimeProvider.System);
        var start = DateTimeOffset.UtcNow.AddSeconds(-10);
        var end = start.AddMinutes(1);
        var token = TestContext.Current.CancellationToken;
        void Set(AuthoritativeEventStream source)
        {
            reader.ReadAsync(source.Identity, token).Returns(new AuthoritativeStreamReadResult(source, null));
            metadata.ReadAsync(source.Identity, token).Returns(new NativeSourceObservation(source.NativeProof!, source.ObservedAt));
        }

        Set(tenant);
        Set(global);
        (await authority.ObserveAsync("tenant-a", "actor", "admin", start, end, token)).ShouldNotBeNull();
        switch (change)
        {
            case "metadata": Set(tenant with { Events = [tenant.Events[0] with { MetadataVersion = 2 }, tenant.Events[1]] }); break;
            case "payload": Set(tenant with { Events = [tenant.Events[0] with { PayloadVersion = 2 }, tenant.Events[1]] }); break;
            case "zero": Set(tenant with { Events = [tenant.Events[0] with { PayloadVersion = 0 }, tenant.Events[1]] }); break;
            case "duplicate": Set(tenant with { Events = [tenant.Events[0] with
                { Payload = """{"name":"a","Name":"b"}"""u8.ToArray() }, tenant.Events[1]] }); break;
            case "role": Set(TenantReadAuthorityQueryHandlerTests.Source(TenantRole.TenantReader)); break;
            case "removed": Set(TenantReadAuthorityQueryHandlerTests.Source(TenantRole.TenantOwner, revoked: true)); break;
            case "disabled": Set(TenantReadAuthorityQueryHandlerTests.Source(TenantRole.TenantOwner, disabled: true)); break;
            case "operator": Set(GlobalAdministratorSourceFixture.Source(revoked: true)); break;
            case "tenant-gap": Set(tenant with { Events = [tenant.Events[1]] }); break;
            case "global-gap": Set(global with { Events = [] }); break;
            case "regression": metadata.ReadAsync(tenant.Identity, token).Returns(
                new NativeSourceObservation(tenant.NativeProof! with { HeadSequence = 1 }, tenant.ObservedAt)); break;
            case "stale": start = DateTimeOffset.UtcNow; break;
            case "expiry": end = DateTimeOffset.UtcNow; break;
        }
        (await authority.ObserveAsync("tenant-a", "actor", "admin", start, end, token)).ShouldBeNull();
    }
}
