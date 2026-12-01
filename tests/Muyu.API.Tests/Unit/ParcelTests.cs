using Muyu.Modules.ParcelManagement.Domain;
using Xunit;

namespace Muyu.API.Tests.Unit;

/// <summary>Domain rules for registering a parcel under a farmer account.</summary>
public sealed class ParcelTests
{
    private const string Polygon = """{"type":"Polygon","coordinates":[[[-72.0,-13.5],[-72.0,-13.4],[-71.9,-13.4],[-72.0,-13.5]]]}""";

    private static GPSBoundary Boundary() => GPSBoundary.Create(Polygon, 3.25m);

    [Fact]
    public void Register_assigns_the_parcel_to_its_farmer_as_a_draft()
    {
        var farmer = Guid.NewGuid();

        var parcel = Parcel.Register(farmer, "  Esperanza  ", Boundary());

        Assert.Equal(farmer, parcel.ProducerId);
        Assert.Equal("Esperanza", parcel.Name);
        Assert.Equal(ParcelStatus.Draft, parcel.Status);
        var registered = Assert.IsType<ParcelRegisteredDomainEvent>(Assert.Single(parcel.GetDomainEvents()));
        Assert.Equal(farmer, registered.ProducerId);
    }

    [Fact]
    public void Register_rejects_a_parcel_without_a_farmer()
    {
        Assert.Throws<ArgumentException>(() => Parcel.Register(Guid.Empty, "Esperanza", Boundary()));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Register_rejects_a_blank_name(string name)
    {
        Assert.Throws<ArgumentException>(() => Parcel.Register(Guid.NewGuid(), name, Boundary()));
    }

    [Fact]
    public void Register_rejects_a_missing_boundary()
    {
        Assert.Throws<ArgumentNullException>(() => Parcel.Register(Guid.NewGuid(), "Esperanza", null!));
    }

    [Fact]
    public void Boundary_keeps_a_valid_polygon_and_rounds_the_area()
    {
        var boundary = GPSBoundary.Create(Polygon, 3.123456m);

        Assert.Equal(3.1235m, boundary.AreaHectares);
        Assert.Equal(Polygon, boundary.GeoJson);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Boundary_rejects_an_area_that_is_not_positive(double area)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => GPSBoundary.Create(Polygon, (decimal)area));
    }

    [Fact]
    public void Boundary_rejects_geojson_that_is_not_a_polygon()
    {
        Assert.Throws<ArgumentException>(() =>
            GPSBoundary.Create("""{"type":"Point","coordinates":[-72.0,-13.5]}""", 1m));
    }

    [Fact]
    public void An_active_parcel_can_be_suspended_but_an_archived_one_cannot_be_activated()
    {
        var parcel = Parcel.Register(Guid.NewGuid(), "Esperanza", Boundary());

        parcel.Activate();
        parcel.Suspend();
        Assert.Equal(ParcelStatus.Suspended, parcel.Status);

        parcel.Archive();
        Assert.Throws<InvalidOperationException>(parcel.Activate);
    }

    [Fact]
    public void Only_an_active_parcel_can_be_suspended()
    {
        var parcel = Parcel.Register(Guid.NewGuid(), "Esperanza", Boundary());

        Assert.Throws<InvalidOperationException>(parcel.Suspend);
    }
}
