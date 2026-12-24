using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using KUKULCAN.SharedKernel.Tenants.Domain.Enums;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;
using NUnit.Framework;

namespace KUKULCAN.SharedKernel.Tenants.Domain.UnitTests;

/// <summary>Verifies stable Tenant legal identities and immutable version history.</summary>
[TestFixture]
public sealed class TenantLegalIdentityTests
{
    private static readonly DateTimeOffset ValidFrom = DateTimeOffset.Parse("2026-01-01T00:00:00Z");
    private static readonly DateTimeOffset RecordedAt = DateTimeOffset.Parse("2026-01-02T10:00:00Z");

    private static ActorReference HumanActor() => ActorReference.Create(
        ActorType.Human, "user-123", "HostAuth", "Legal administrator");

    private static TenantLegalIdentity CreateIdentity() => TenantLegalIdentity.Create(
        Guid.NewGuid(), Guid.NewGuid(), "es", "tax_id", Guid.NewGuid(),
        "B-12345678", "B12345678", ValidFrom, RecordedAt,
        "Spanish Tax Agency registry", "evidence-version-001", HumanActor());

    /// <summary>Verifies Create_PreservesStableIdentityAndInitialVersion.</summary>
    [Test]
    public void Create_PreservesStableIdentityAndInitialVersion()
    {
        Guid identityId = Guid.NewGuid();
        Guid tenantId = Guid.NewGuid();
        Guid versionId = Guid.NewGuid();
        DateTimeOffset localRecordedAt = DateTimeOffset.Parse("2026-01-02T11:00:00+01:00");
        ActorReference actor = HumanActor();

        TenantLegalIdentity identity = TenantLegalIdentity.Create(
            identityId, tenantId, "es", "tax_id", versionId,
            "B-12345678", "B12345678", ValidFrom, localRecordedAt,
            "Spanish Tax Agency registry", "evidence-version-001", actor);

        Assert.Multiple(() =>
        {
            Assert.That(identity.TenantLegalIdentityId, Is.EqualTo(identityId));
            Assert.That(identity.TenantId, Is.EqualTo(tenantId));
            Assert.That(identity.JurisdictionCode, Is.EqualTo("ES"));
            Assert.That(identity.IdentifierType, Is.EqualTo("TAX_ID"));
            Assert.That(identity.Version, Is.EqualTo(1));
            Assert.That(identity.Versions, Has.Count.EqualTo(1));
            Assert.That(identity.CurrentVersion.VersionNumber, Is.EqualTo(1));
            Assert.That(identity.CurrentVersion.TenantLegalIdentityVersionId, Is.EqualTo(versionId));
            Assert.That(identity.CurrentVersion.JurisdictionCode, Is.EqualTo("ES"));
            Assert.That(identity.CurrentVersion.IdentifierType, Is.EqualTo("TAX_ID"));
            Assert.That(identity.CurrentVersion.OriginalIdentifier, Is.EqualTo("B-12345678"));
            Assert.That(identity.CurrentVersion.CurrentNormalizedIdentifier, Is.EqualTo("B12345678"));
            Assert.That(identity.CurrentVersion.NormalizedIdentifier, Is.EqualTo("B12345678"));
            Assert.That(identity.CurrentVersion.ValidFromUtc, Is.EqualTo(ValidFrom));
            Assert.That(identity.CurrentVersion.ValidUntilUtc, Is.Null);
            Assert.That(identity.CurrentVersion.RecordedAtUtc, Is.EqualTo(RecordedAt));
            Assert.That(identity.CurrentVersion.SourceReference, Is.EqualTo("Spanish Tax Agency registry"));
            Assert.That(identity.CurrentVersion.EvidenceReference, Is.EqualTo("evidence-version-001"));
            Assert.That(identity.CurrentVersion.Actor, Is.EqualTo(actor));
        });
    }

    /// <summary>Verifies AddVersion_ClosesPreviousValidityAndPreservesPreviousValues.</summary>
    [Test]
    public void AddVersion_ClosesPreviousValidityAndPreservesPreviousValues()
    {
        TenantLegalIdentity identity = CreateIdentity();
        TenantLegalIdentityVersion previous = identity.CurrentVersion;
        DateTimeOffset nextValidFrom = DateTimeOffset.Parse("2026-06-01T00:00:00Z");
        Guid nextVersionId = Guid.NewGuid();

        identity.AddVersion(nextVersionId, "B-87654321", "B87654321", nextValidFrom,
            nextValidFrom.AddHours(2), "Spanish Tax Agency registry", "evidence-version-002", HumanActor());

        Assert.Multiple(() =>
        {
            Assert.That(identity.TenantId, Is.Not.EqualTo(Guid.Empty));
            Assert.That(identity.Versions, Has.Count.EqualTo(2));
            Assert.That(identity.Version, Is.EqualTo(2));
            Assert.That(previous.OriginalIdentifier, Is.EqualTo("B-12345678"));
            Assert.That(previous.NormalizedIdentifier, Is.EqualTo("B12345678"));
            Assert.That(previous.ValidUntilUtc, Is.EqualTo(nextValidFrom));
            Assert.That(previous.CurrentNormalizedIdentifier, Is.Null);
            Assert.That(previous.CurrentVersionIdentityId, Is.Null);
            Assert.That(identity.CurrentVersion.CurrentVersionIdentityId, Is.EqualTo(identity.TenantLegalIdentityId));
            Assert.That(identity.CurrentVersion.TenantLegalIdentityVersionId, Is.EqualTo(nextVersionId));
            Assert.That(identity.CurrentVersion.VersionNumber, Is.EqualTo(2));
            Assert.That(identity.CurrentVersion.ValidFromUtc, Is.EqualTo(nextValidFrom));
            Assert.That(identity.CurrentVersion.ValidUntilUtc, Is.Null);
            Assert.That(identity.Versions.Count(item => item.IsCurrent), Is.EqualTo(1));
        });
    }

    /// <summary>Verifies AddVersion_RequiresStrictlyIncreasingEffectiveTime.</summary>
    [Test]
    public void AddVersion_RequiresStrictlyIncreasingEffectiveTime()
    {
        TenantLegalIdentity identity = CreateIdentity();

        Assert.Throws<InvalidOperationException>(() => identity.AddVersion(
            Guid.NewGuid(), "B-2", "B2", ValidFrom, RecordedAt,
            "Official registry", null, HumanActor()));
        Assert.Throws<InvalidOperationException>(() => identity.AddVersion(
            Guid.NewGuid(), "B-2", "B2", ValidFrom.AddDays(-1), RecordedAt,
            "Official registry", null, HumanActor()));
    }

    /// <summary>Verifies Create_RejectsEmptyIdentifiersAndInvalidReferences.</summary>
    [Test]
    public void Create_RejectsEmptyIdentifiersAndInvalidReferences()
    {
        Assert.Throws<ArgumentException>(() => TenantLegalIdentity.Create(
            Guid.Empty, Guid.NewGuid(), "ES", "TAX_ID", Guid.NewGuid(), "A1", "A1",
            ValidFrom, RecordedAt, "Registry", null, HumanActor()));
        Assert.Throws<ArgumentException>(() => TenantLegalIdentity.Create(
            Guid.NewGuid(), Guid.Empty, "ES", "TAX_ID", Guid.NewGuid(), "A1", "A1",
            ValidFrom, RecordedAt, "Registry", null, HumanActor()));
        Assert.Throws<ArgumentException>(() => TenantLegalIdentity.Create(
            Guid.NewGuid(), Guid.NewGuid(), "ES", "TAX_ID", Guid.Empty, "A1", "A1",
            ValidFrom, RecordedAt, "Registry", null, HumanActor()));
    }

    /// <summary>Verifies Create_RequiresJurisdictionTypeOriginalNormalizedAndSource.</summary>
    [Test]
    public void Create_RequiresJurisdictionTypeOriginalNormalizedAndSource()
    {
        Assert.Throws<ArgumentException>(() => TenantLegalIdentity.Create(
            Guid.NewGuid(), Guid.NewGuid(), " ", "TAX_ID", Guid.NewGuid(), "A1", "A1",
            ValidFrom, RecordedAt, "Registry", null, HumanActor()));
        Assert.Throws<ArgumentException>(() => TenantLegalIdentity.Create(
            Guid.NewGuid(), Guid.NewGuid(), "ES", " ", Guid.NewGuid(), "A1", "A1",
            ValidFrom, RecordedAt, "Registry", null, HumanActor()));
        Assert.Throws<ArgumentException>(() => TenantLegalIdentity.Create(
            Guid.NewGuid(), Guid.NewGuid(), "ES", "TAX_ID", Guid.NewGuid(), " ", "A1",
            ValidFrom, RecordedAt, "Registry", null, HumanActor()));
        Assert.Throws<ArgumentException>(() => TenantLegalIdentity.Create(
            Guid.NewGuid(), Guid.NewGuid(), "ES", "TAX_ID", Guid.NewGuid(), "A1", " ",
            ValidFrom, RecordedAt, "Registry", null, HumanActor()));
        Assert.Throws<ArgumentException>(() => TenantLegalIdentity.Create(
            Guid.NewGuid(), Guid.NewGuid(), "ES", "TAX_ID", Guid.NewGuid(), "A1", "A1",
            ValidFrom, RecordedAt, " ", null, HumanActor()));
    }

    /// <summary>Verifies Create_RequiresActor.</summary>
    [Test]
    public void Create_RequiresActor()
    {
        Assert.Throws<ArgumentNullException>(() => TenantLegalIdentity.Create(
            Guid.NewGuid(), Guid.NewGuid(), "ES", "TAX_ID", Guid.NewGuid(), "A1", "A1",
            ValidFrom, RecordedAt, "Registry", null, null!));
    }

    /// <summary>Verifies AddVersion_RejectsReusedVersionIdentifier.</summary>
    [Test]
    public void AddVersion_RejectsReusedVersionIdentifier()
    {
        TenantLegalIdentity identity = CreateIdentity();

        Assert.Throws<InvalidOperationException>(() => identity.AddVersion(
            identity.CurrentVersion.TenantLegalIdentityVersionId, "B-2", "B2", ValidFrom.AddDays(1),
            RecordedAt.AddDays(1), "Official registry", null, HumanActor()));
    }

    /// <summary>Verifies TenantLegalIdentity_RejectsValuesBeyondTheDocumentedStorageLimits.</summary>
    [Test]
    public void TenantLegalIdentity_RejectsOversizedIdentifierAndReferenceValues()
    {
        TenantLegalIdentity identity = CreateIdentity();
        string oversized = new('X', 513);
        Assert.Throws<ArgumentOutOfRangeException>(() => identity.AddVersion(
            Guid.NewGuid(), oversized, "B2", ValidFrom.AddDays(1), RecordedAt,
            "Official registry", null, HumanActor()));
        Assert.Throws<ArgumentOutOfRangeException>(() => identity.AddVersion(
            Guid.NewGuid(), "B2", oversized, ValidFrom.AddDays(1), RecordedAt,
            "Official registry", null, HumanActor()));
        Assert.Throws<ArgumentOutOfRangeException>(() => identity.AddVersion(
            Guid.NewGuid(), "B2", "B2", ValidFrom.AddDays(1), RecordedAt,
            oversized, null, HumanActor()));
        Assert.Throws<ArgumentOutOfRangeException>(() => identity.AddVersion(
            Guid.NewGuid(), "B2", "B2", ValidFrom.AddDays(1), RecordedAt,
            "Official registry", new string('E', 257), HumanActor()));
    }

    /// <summary>Verifies jurisdiction and identifier type codes use the canonical ASCII alphabet.</summary>
    [Test]
    public void Create_RejectsInvalidOrOversizedLegalIdentityCodes()
    {
        Assert.Throws<ArgumentException>(() => TenantLegalIdentity.Create(
            Guid.NewGuid(), Guid.NewGuid(), "ES-1", "TAX_ID", Guid.NewGuid(), "A1", "A1",
            ValidFrom, RecordedAt, "Registry", null, HumanActor()));
        Assert.Throws<ArgumentException>(() => TenantLegalIdentity.Create(
            Guid.NewGuid(), Guid.NewGuid(), "ES", "TAX ID", Guid.NewGuid(), "A1", "A1",
            ValidFrom, RecordedAt, "Registry", null, HumanActor()));
        Assert.Throws<ArgumentException>(() => TenantLegalIdentity.Create(
            Guid.NewGuid(), Guid.NewGuid(), new string('A', 65), "TAX_ID", Guid.NewGuid(), "A1", "A1",
            ValidFrom, RecordedAt, "Registry", null, HumanActor()));
    }

    /// <summary>Verifies ActorReference_ValidatesAndPreservesImmutableSnapshot.</summary>
    [Test]
    public void ActorReference_ValidatesAndPreservesImmutableSnapshot()
    {
        ActorReference actor = ActorReference.Create(ActorType.Service, "tenant-admin", "Tenants", null);

        Assert.Multiple(() =>
        {
            Assert.That(actor.ActorType, Is.EqualTo(ActorType.Service));
            Assert.That(actor.ActorId, Is.EqualTo("tenant-admin"));
            Assert.That(actor.ActorSource, Is.EqualTo("Tenants"));
            Assert.That(actor.DisplayReference, Is.Null);
        });
        Assert.Throws<ArgumentOutOfRangeException>(() => ActorReference.Create(
            (ActorType)99, "id", "source", null));
        Assert.Throws<ArgumentException>(() => ActorReference.Create(ActorType.System, " ", "source", null));
        Assert.Throws<ArgumentException>(() => ActorReference.Create(ActorType.System, "id", " ", null));
        Assert.Throws<ArgumentOutOfRangeException>(() => ActorReference.Create(ActorType.System,
            new string('I', 257), "source", null));
        Assert.Throws<ArgumentOutOfRangeException>(() => ActorReference.Create(ActorType.System,
            "id", new string('S', 129), null));
        Assert.Throws<ArgumentOutOfRangeException>(() => ActorReference.Create(ActorType.System,
            "id", "source", new string('D', 257)));
    }
}
