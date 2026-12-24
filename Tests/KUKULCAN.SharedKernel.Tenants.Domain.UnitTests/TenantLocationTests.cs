using KUKULCAN.SharedKernel.Tenants.Domain.Entities;
using KUKULCAN.SharedKernel.Tenants.Domain.Enums;
using KUKULCAN.SharedKernel.Tenants.Domain.ValueObjects;
using NUnit.Framework;

namespace KUKULCAN.SharedKernel.Tenants.Domain.UnitTests;

/// <summary>Verifies stable Tenant locations, temporal versions and version-specific purposes.</summary>
[TestFixture]
public sealed class TenantLocationTests
{
    private static readonly DateTimeOffset ValidFrom = DateTimeOffset.Parse("2026-01-01T00:00:00Z");
    private static readonly DateTimeOffset RecordedAt = DateTimeOffset.Parse("2026-01-02T10:00:00Z");

    private static ActorReference Actor() =>
        ActorReference.Create(ActorType.Human, "user-123", "HostAuth", "Location administrator");

    private static TenantLocation CreateLocation() => TenantLocation.Create(
        Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), TenantLocationAddress.Create("ES", null, "Madrid", null, null, "Test address", null, null), "Europe/Madrid", null, true,
        ValidFrom, RecordedAt, "Tenant administration", "evidence-001", Actor(),
        [TenantLocationPurpose.Legal, TenantLocationPurpose.Fiscal]);

    /// <summary>Verifies creation of a stable identity and its first version.</summary>
    [Test]
    public void Create_PreservesStableIdentityAndInitialVersion()
    {
        Guid locationId = Guid.NewGuid();
        Guid tenantId = Guid.NewGuid();
        Guid versionId = Guid.NewGuid();
        ActorReference actor = Actor();

        TenantLocation location = TenantLocation.Create(
            locationId, tenantId, versionId, TenantLocationAddress.Create("ES", null, "Madrid", null, null, "Test address", null, null), "Europe/Madrid", null, true, ValidFrom, RecordedAt,
            "Tenant administration", "evidence-001", actor,
            [TenantLocationPurpose.Legal, TenantLocationPurpose.Fiscal]);

        Assert.Multiple(() =>
        {
            Assert.That(location.TenantLocationId, Is.EqualTo(locationId));
            Assert.That(location.TenantId, Is.EqualTo(tenantId));
            Assert.That(location.Version, Is.EqualTo(1));
            Assert.That(location.Versions, Has.Count.EqualTo(1));
            Assert.That(location.CurrentVersion.TenantLocationVersionId, Is.EqualTo(versionId));
            Assert.That(location.CurrentVersion.VersionNumber, Is.EqualTo(1));
            Assert.That(location.CurrentVersion.IsMain, Is.True);
            Assert.That(location.CurrentVersion.ValidFromUtc, Is.EqualTo(ValidFrom));
            Assert.That(location.CurrentVersion.ValidUntilUtc, Is.Null);
            Assert.That(location.CurrentVersion.RecordedAtUtc, Is.EqualTo(RecordedAt));
            Assert.That(location.CurrentVersion.SourceReference, Is.EqualTo("Tenant administration"));
            Assert.That(location.CurrentVersion.EvidenceReference, Is.EqualTo("evidence-001"));
            Assert.That(location.CurrentVersion.Actor, Is.EqualTo(actor));
            Assert.That(location.CurrentVersion.Purposes,
                Is.EquivalentTo(new[] { TenantLocationPurpose.Legal, TenantLocationPurpose.Fiscal }));
        });
    }

    /// <summary>Verifies the AddVersion ClosesPreviousVersionAndAllowsPurposeChanges invariant.</summary>
    [Test]
    public void AddVersion_ClosesPreviousVersionAndAllowsPurposeChanges()
    {
        TenantLocation location = CreateLocation();
        TenantLocationVersion previous = location.CurrentVersion;
        DateTimeOffset nextValidFrom = ValidFrom.AddMonths(3);
        Guid nextVersionId = Guid.NewGuid();

        location.AddVersion(nextVersionId, TenantLocationAddress.Create("ES", null, "Madrid", null, null, "Test address", null, null), "Europe/Madrid", null, false, nextValidFrom, nextValidFrom.AddHours(1),
            "Tenant administration", "evidence-002", Actor(),
            [TenantLocationPurpose.Operational]);

        Assert.Multiple(() =>
        {
            Assert.That(location.TenantLocationId, Is.Not.EqualTo(Guid.Empty));
            Assert.That(location.Versions, Has.Count.EqualTo(2));
            Assert.That(location.Version, Is.EqualTo(2));
            Assert.That(previous.ValidUntilUtc, Is.EqualTo(nextValidFrom));
            Assert.That(previous.IsMain, Is.True);
            Assert.That(previous.Purposes,
                Is.EquivalentTo(new[] { TenantLocationPurpose.Legal, TenantLocationPurpose.Fiscal }));
            Assert.That(location.CurrentVersion.TenantLocationVersionId, Is.EqualTo(nextVersionId));
            Assert.That(location.CurrentVersion.VersionNumber, Is.EqualTo(2));
            Assert.That(location.CurrentVersion.IsMain, Is.False);
            Assert.That(location.CurrentVersion.ValidFromUtc, Is.EqualTo(nextValidFrom));
            Assert.That(location.CurrentVersion.ValidUntilUtc, Is.Null);
            Assert.That(location.CurrentVersion.Purposes,
                Is.EquivalentTo(new[] { TenantLocationPurpose.Operational }));
            Assert.That(location.Versions.Count(version => version.IsCurrent), Is.EqualTo(1));
        });
    }

    /// <summary>Verifies the Create AllowsMultiplePurposesOnTheSameVersion invariant.</summary>
    [Test]
    public void Create_AllowsMultiplePurposesOnTheSameVersion()
    {
        TenantLocation location = TenantLocation.Create(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), TenantLocationAddress.Create("ES", null, "Madrid", null, null, "Test address", null, null), "Europe/Madrid", null, false, ValidFrom, RecordedAt,
            "Tenant administration", null, Actor(),
            [TenantLocationPurpose.Legal, TenantLocationPurpose.Fiscal, TenantLocationPurpose.Operational]);

        Assert.That(location.CurrentVersion.Purposes, Has.Count.EqualTo(3));
    }

    /// <summary>Verifies the Create RejectsDuplicatePurposes invariant.</summary>
    [Test]
    public void Create_RejectsDuplicatePurposes()
    {
        Assert.Throws<ArgumentException>(() => TenantLocation.Create(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), TenantLocationAddress.Create("ES", null, "Madrid", null, null, "Test address", null, null), "Europe/Madrid", null, false, ValidFrom, RecordedAt,
            "Tenant administration", null, Actor(),
            [TenantLocationPurpose.Legal, TenantLocationPurpose.Legal]));
    }

    /// <summary>Verifies the Create RejectsEmptyIdentifiers invariant.</summary>
    [Test]
    public void Create_RejectsEmptyIdentifiers()
    {
        Assert.Throws<ArgumentException>(() => TenantLocation.Create(
            Guid.Empty, Guid.NewGuid(), Guid.NewGuid(), TenantLocationAddress.Create("ES", null, "Madrid", null, null, "Test address", null, null), "Europe/Madrid", null, false, ValidFrom, RecordedAt,
            "Tenant administration", null, Actor(), []));
        Assert.Throws<ArgumentException>(() => TenantLocation.Create(
            Guid.NewGuid(), Guid.Empty, Guid.NewGuid(), TenantLocationAddress.Create("ES", null, "Madrid", null, null, "Test address", null, null), "Europe/Madrid", null, false, ValidFrom, RecordedAt,
            "Tenant administration", null, Actor(), []));
        Assert.Throws<ArgumentException>(() => TenantLocation.Create(
            Guid.NewGuid(), Guid.NewGuid(), Guid.Empty, TenantLocationAddress.Create("ES", null, "Madrid", null, null, "Test address", null, null), "Europe/Madrid", null, false, ValidFrom, RecordedAt,
            "Tenant administration", null, Actor(), []));
    }

    /// <summary>Verifies the AddVersion RequiresStrictlyIncreasingEffectiveTime invariant.</summary>
    [Test]
    public void AddVersion_RequiresStrictlyIncreasingEffectiveTime()
    {
        TenantLocation location = CreateLocation();

        Assert.Throws<InvalidOperationException>(() => location.AddVersion(
            Guid.NewGuid(), TenantLocationAddress.Create("ES", null, "Madrid", null, null, "Test address", null, null), "Europe/Madrid", null, false, ValidFrom, RecordedAt.AddDays(1),
            "Tenant administration", null, Actor(), []));
        Assert.Throws<InvalidOperationException>(() => location.AddVersion(
            Guid.NewGuid(), TenantLocationAddress.Create("ES", null, "Madrid", null, null, "Test address", null, null), "Europe/Madrid", null, false, ValidFrom.AddDays(-1), RecordedAt.AddDays(1),
            "Tenant administration", null, Actor(), []));
    }

    /// <summary>Verifies the AddVersion RejectsReusedVersionIdentifier invariant.</summary>
    [Test]
    public void AddVersion_RejectsReusedVersionIdentifier()
    {
        TenantLocation location = CreateLocation();

        Assert.Throws<InvalidOperationException>(() => location.AddVersion(
            location.CurrentVersion.TenantLocationVersionId, TenantLocationAddress.Create("ES", null, "Madrid", null, null, "Test address", null, null), "Europe/Madrid", null, false, ValidFrom.AddDays(1),
            RecordedAt.AddDays(1), "Tenant administration", null, Actor(), []));
    }

    /// <summary>Verifies the Create RequiresSourceAndActor invariant.</summary>
    [Test]
    public void Create_RequiresSourceAndActor()
    {
        Assert.Throws<ArgumentException>(() => TenantLocation.Create(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), TenantLocationAddress.Create("ES", null, "Madrid", null, null, "Test address", null, null), "Europe/Madrid", null, false, ValidFrom, RecordedAt,
            " ", null, Actor(), []));
        Assert.Throws<ArgumentNullException>(() => TenantLocation.Create(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), TenantLocationAddress.Create("ES", null, "Madrid", null, null, "Test address", null, null), "Europe/Madrid", null, false, ValidFrom, RecordedAt,
            "Tenant administration", null, null!, []));
    }

    /// <summary>Verifies reference length limits and the allowed purpose vocabulary.</summary>
    [Test]
    public void AddVersion_RejectsExcessiveReferencesAndUndefinedPurposes()
    {
        TenantLocation location = CreateLocation();

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => location.AddVersion(
                Guid.NewGuid(), TenantLocationAddress.Create("ES", null, "Madrid", null, null, "Test address", null, null), "Europe/Madrid", null, false, ValidFrom.AddMonths(1), RecordedAt.AddMonths(1),
                new string('s', 513), null, Actor(), []));
            Assert.Throws<ArgumentOutOfRangeException>(() => location.AddVersion(
                Guid.NewGuid(), TenantLocationAddress.Create("ES", null, "Madrid", null, null, "Test address", null, null), "Europe/Madrid", null, false, ValidFrom.AddMonths(1), RecordedAt.AddMonths(1),
                "Tenant administration", new string('e', 257), Actor(), []));
            Assert.Throws<ArgumentOutOfRangeException>(() => location.AddVersion(
                Guid.NewGuid(), TenantLocationAddress.Create("ES", null, "Madrid", null, null, "Test address", null, null), "Europe/Madrid", null, false, ValidFrom.AddMonths(1), RecordedAt.AddMonths(1),
                "Tenant administration", null, Actor(), [(TenantLocationPurpose)999]));
        });
    }


    /// <summary>Verifies structured address, IANA time zone and optional calendar version are preserved.</summary>
    [Test]
    public void Create_PreservesAddressTimeZoneAndTerritorialCalendarVersion()
    {
        TenantLocationAddress address = TenantLocationAddress.Create(
            "ES", "Catalonia", "Barcelona", "Eixample", "08001",
            "Carrer de la Diputacio 1", "Floor 2", null);
        Guid calendarVersionId = Guid.NewGuid();

        TenantLocation location = TenantLocation.Create(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), address, "Europe/Madrid",
            calendarVersionId, true, ValidFrom, RecordedAt, "Tenant administration",
            "evidence-001", Actor(), [TenantLocationPurpose.Legal]);

        Assert.Multiple(() =>
        {
            Assert.That(location.CurrentVersion.Address, Is.EqualTo(address));
            Assert.That(location.CurrentVersion.Address.CountryCode, Is.EqualTo("ES"));
            Assert.That(location.CurrentVersion.Address.AdministrativeArea, Is.EqualTo("Catalonia"));
            Assert.That(location.CurrentVersion.Address.Locality, Is.EqualTo("Barcelona"));
            Assert.That(location.CurrentVersion.Address.DependentLocality, Is.EqualTo("Eixample"));
            Assert.That(location.CurrentVersion.Address.PostalCode, Is.EqualTo("08001"));
            Assert.That(location.CurrentVersion.Address.AddressLine1, Is.EqualTo("Carrer de la Diputacio 1"));
            Assert.That(location.CurrentVersion.Address.AddressLine2, Is.EqualTo("Floor 2"));
            Assert.That(location.CurrentVersion.Address.AddressLine3, Is.Null);
            Assert.That(location.CurrentVersion.TimeZoneId, Is.EqualTo("Europe/Madrid"));
            Assert.That(location.CurrentVersion.TerritorialCalendarVersionId, Is.EqualTo(calendarVersionId));
        });
    }

    /// <summary>Verifies ordinary locations may omit a territorial calendar version.</summary>
    [Test]
    public void Create_AllowsNullTerritorialCalendarVersion()
    {
        TenantLocationAddress address = TenantLocationAddress.Create(
            "US", null, "New York", null, null, "10 Broadway", null, null);

        TenantLocation location = TenantLocation.Create(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), address, "America/New_York",
            null, false, ValidFrom, RecordedAt, "Tenant administration", null, Actor(), []);

        Assert.That(location.CurrentVersion.TerritorialCalendarVersionId, Is.Null);
    }

    /// <summary>Verifies time-zone identifiers must be valid IANA TZDB identifiers.</summary>
    [TestCase("Pacific Standard Time")]
    [TestCase("Mars/Olympus_Mons")]
    [TestCase("")]
    public void Create_RejectsInvalidTimeZoneIdentifier(string timeZoneId)
    {
        TenantLocationAddress address = TenantLocationAddress.Create(
            "ES", null, "Barcelona", null, null, "Address line", null, null);

        Assert.Throws<ArgumentException>(() => TenantLocation.Create(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), address, timeZoneId, null, false,
            ValidFrom, RecordedAt, "Tenant administration", null, Actor(), []));
    }

    /// <summary>Verifies address value objects reject invalid country codes and missing primary address lines.</summary>
    [Test]
    public void Address_RejectsInvalidCountryCodeAndMissingPrimaryLine()
    {
        Assert.Throws<ArgumentException>(() => TenantLocationAddress.Create(
            "esp", null, "Barcelona", null, null, "Address line", null, null));
        Assert.Throws<ArgumentException>(() => TenantLocationAddress.Create(
            "ZZ", null, "Barcelona", null, null, "Address line", null, null));
        Assert.Throws<ArgumentException>(() => TenantLocationAddress.Create(
            "1S", null, "Barcelona", null, null, "Address line", null, null));
        Assert.Throws<ArgumentException>(() => TenantLocationAddress.Create(
            "[S", null, "Barcelona", null, null, "Address line", null, null));
        Assert.Throws<ArgumentException>(() => TenantLocationAddress.Create(
            "ES", null, "Barcelona", null, null, " ", null, null));
    }


    /// <summary>Verifies UTC is accepted as a canonical IANA time-zone identifier.</summary>
    [Test]
    public void Create_AcceptsUtcTimeZoneIdentifier()
    {
        TenantLocationAddress address = TenantLocationAddress.Create(
            "ES", null, "Madrid", null, null, "Address line", null, null);
        TenantLocation location = TenantLocation.Create(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), address, "UTC", null, false,
            ValidFrom, RecordedAt, "Tenant administration", null, Actor(), []);

        Assert.That(location.CurrentVersion.TimeZoneId, Is.EqualTo("UTC"));
    }

    /// <summary>Verifies required address and non-empty optional calendar version references.</summary>
    [Test]
    public void Create_RequiresAddressAndRejectsEmptyCalendarVersionIdentifier()
    {
        Assert.Throws<ArgumentNullException>(() => TenantLocation.Create(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null!, "Europe/Madrid", null, false,
            ValidFrom, RecordedAt, "Tenant administration", null, Actor(), []));

        TenantLocationAddress address = TenantLocationAddress.Create(
            "ES", null, "Madrid", null, null, "Address line", null, null);
        Assert.Throws<ArgumentException>(() => TenantLocation.Create(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), address, "Europe/Madrid", Guid.Empty, false,
            ValidFrom, RecordedAt, "Tenant administration", null, Actor(), []));
    }

    /// <summary>Verifies changes to address, time zone and calendar reference create a new immutable version.</summary>
    [Test]
    public void AddVersion_PreservesPreviousAddressTimeZoneAndCalendarReference()
    {
        TenantLocationAddress firstAddress = TenantLocationAddress.Create(
            "ES", "Catalonia", "Barcelona", null, "08001", "Old address", null, null);
        TenantLocationAddress secondAddress = TenantLocationAddress.Create(
            "ES", "Catalonia", "Barcelona", null, "08002", "New address", null, null);
        Guid firstCalendarId = Guid.NewGuid();
        Guid secondCalendarId = Guid.NewGuid();
        TenantLocation location = TenantLocation.Create(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), firstAddress, "Europe/Madrid",
            firstCalendarId, true, ValidFrom, RecordedAt, "Tenant administration", null, Actor(), []);
        TenantLocationVersion previous = location.CurrentVersion;

        location.AddVersion(Guid.NewGuid(), secondAddress, "Europe/Paris", secondCalendarId, false,
            ValidFrom.AddMonths(1), RecordedAt.AddMonths(1), "Tenant administration", null, Actor(), []);

        Assert.Multiple(() =>
        {
            Assert.That(previous.Address, Is.EqualTo(firstAddress));
            Assert.That(previous.TimeZoneId, Is.EqualTo("Europe/Madrid"));
            Assert.That(previous.TerritorialCalendarVersionId, Is.EqualTo(firstCalendarId));
            Assert.That(previous.ValidUntilUtc, Is.EqualTo(ValidFrom.AddMonths(1)));
            Assert.That(location.CurrentVersion.Address, Is.EqualTo(secondAddress));
            Assert.That(location.CurrentVersion.TimeZoneId, Is.EqualTo("Europe/Paris"));
            Assert.That(location.CurrentVersion.TerritorialCalendarVersionId, Is.EqualTo(secondCalendarId));
        });
    }

    /// <summary>Verifies effective and recorded instants are normalized to UTC.</summary>
    [Test]
    public void Create_NormalizesEffectiveAndRecordedTimestampsToUtc()
    {
        DateTimeOffset validFrom = new(2026, 1, 1, 2, 0, 0, TimeSpan.FromHours(2));
        DateTimeOffset recordedAt = new(2026, 1, 2, 12, 0, 0, TimeSpan.FromHours(2));

        TenantLocation location = TenantLocation.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), TenantLocationAddress.Create("ES", null, "Madrid", null, null, "Test address", null, null), "Europe/Madrid", null, false, validFrom, recordedAt, "Tenant administration", null, Actor(), []);

        Assert.Multiple(() =>
        {
            Assert.That(location.CurrentVersion.ValidFromUtc, Is.EqualTo(validFrom.ToUniversalTime()));
            Assert.That(location.CurrentVersion.RecordedAtUtc, Is.EqualTo(recordedAt.ToUniversalTime()));
            Assert.That(location.CurrentVersion.ValidFromUtc.Offset, Is.EqualTo(TimeSpan.Zero));
            Assert.That(location.CurrentVersion.RecordedAtUtc.Offset, Is.EqualTo(TimeSpan.Zero));
        });
    }
}
