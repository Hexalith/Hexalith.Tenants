using Hexalith.EventStore.Client.Streams;
using Hexalith.EventStore.Contracts.Streams;
using Hexalith.Tenants.Authorization;
using Hexalith.Tenants.Contracts.Enums;
using Hexalith.Tenants.Server.Tests.Queries;

using NSubstitute;
using Shouldly;

namespace Hexalith.Tenants.Server.Tests.Authorization;

public sealed class BindingReaderAuthorityTests
{
    [Theory]
    [InlineData("system")]
    [InlineData("empty")]
    [InlineData("start-offset")]
    [InlineData("end-offset")]
    [InlineData("future-start")]
    [InlineData("expired")]
    [InlineData("unavailable")]
    [InlineData("no-proof")]
    [InlineData("erased")]
    [InlineData("empty-stream")]
    [InlineData("oversize")]
    [InlineData("wrong-head")]
    [InlineData("offset")]
    [InlineData("stale")]
    [InlineData("future")]
    [InlineData("late-read")]
    [InlineData("metadata")]
    [InlineData("payload")]
    [InlineData("zero")]
    [InlineData("duplicate")]
    [InlineData("gap")]
    [InlineData("disabled")]
    [InlineData("removed")]
    [InlineData("role")]
    [InlineData("no-final")]
    [InlineData("regression")]
    [InlineData("final-offset")]
    [InlineData("final-stale")]
    [InlineData("final-future")]
    [InlineData("rollback")]
    [InlineData("late-final")]
    [InlineData("exception")]
    public async Task DenyUnconfirmedMembershipAfterSuccessfulRead(string change)
    {
        var source = TenantReadAuthorityQueryHandlerTests.Source(TenantRole.TenantReader);
        var reader = Substitute.For<IAuthoritativeEventStreamReader>();
        var metadata = Substitute.For<INativeSourceMetadataReader>();
        var clock = Substitute.For<TimeProvider>();
        var authority = new BindingReaderAuthority(reader, metadata, clock);
        var token = TestContext.Current.CancellationToken;
        var now = source.ObservedAt.AddSeconds(1);
        var start = now.AddSeconds(-5);
        var end = now.AddSeconds(5);
        string tenant = "tenant-a", member = "actor";
        NativeSourceObservation? final = new(source.NativeProof!, source.ObservedAt);
        clock.GetUtcNow().Returns(_ => now);
        bool testing = false;
        reader.ReadAsync(source.Identity, token).Returns(_ =>
        {
            if (testing && change == "exception") throw new IOException();
            if (testing && change == "late-read") now = end;
            return new AuthoritativeStreamReadResult(source, testing && change == "unavailable" ? "missing" : null);
        });
        metadata.ReadAsync(source.Identity, token).Returns(_ =>
        {
            if (testing && change == "rollback") now = source.ObservedAt;
            if (testing && change == "late-final") now = end;
            return final;
        });
        (await authority.ObserveAsync(tenant, member, start, end, token)).ShouldNotBeNull().Allowed.ShouldBeTrue();
        testing = true;
        var offset = TimeSpan.FromHours(1);
        var first = source.Events[0];
        switch (change)
        {
            case "system": tenant = "system"; break;
            case "empty": member = " "; break;
            case "start-offset": start = start.ToOffset(offset); break;
            case "end-offset": end = end.ToOffset(offset); break;
            case "future-start": start = end; break;
            case "expired": end = now; break;
            case "no-proof": source = source with { NativeProof = null }; break;
            case "erased": source = source with { NativeProof = source.NativeProof! with { Erased = true } }; break;
            case "empty-stream": source = source with { Head = 0 }; break;
            case "oversize": source = source with { Head = 10001 }; break;
            case "wrong-head": source = source with { Head = 3 }; break;
            case "offset": source = source with { ObservedAt = now.ToOffset(offset) }; break;
            case "stale": source = source with { ObservedAt = start.AddTicks(-1) }; break;
            case "future": source = source with { ObservedAt = end }; break;
            case "metadata": source = source with { Events = [first with { MetadataVersion = 2 }] }; break;
            case "payload": source = source with { Events = [first with { PayloadVersion = 2 }] }; break;
            case "zero": source = source with { Events = [first with { PayloadVersion = 0 }] }; break;
            case "duplicate": source = source with { Events = [first with { Payload = """{"name":"a","Name":"b"}"""u8.ToArray() }] }; break;
            case "gap": source = source with { Events = [first] }; break;
            case "disabled": source = TenantReadAuthorityQueryHandlerTests.Source(TenantRole.TenantReader, disabled: true); break;
            case "removed": source = TenantReadAuthorityQueryHandlerTests.Source(TenantRole.TenantReader, revoked: true); break;
            case "role": source = TenantReadAuthorityQueryHandlerTests.Source(TenantRole.Unknown); break;
            case "no-final": final = null; break;
            case "regression": final = final with { Proof = final.Proof with { HeadSequence = 1 } }; break;
            case "final-offset": final = final with { ObservedAt = now.ToOffset(offset) }; break;
            case "final-stale": final = final with { ObservedAt = start }; break;
            case "final-future": final = final with { ObservedAt = end }; break;
        }
        (await authority.ObserveAsync(tenant, member, start, end, token)).ShouldBeNull();
    }
}
