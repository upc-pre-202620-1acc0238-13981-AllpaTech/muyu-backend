using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc.Testing;
using Reqnroll;
using Xunit;

namespace Muyu.API.Tests.Features;

/// <summary>Steps for PlotCatalog.feature, run against the real API with a temporary database.</summary>
[Binding]
public sealed class PlotCatalogSteps : IDisposable
{
    private const string Password = "Muyu*2026";
    private static int _sequence = 5000;

    private readonly MuyuApiFactory _factory = new();
    private readonly Dictionary<string, (HttpClient Client, string Email)> _users = new();
    private readonly Dictionary<string, JsonObject> _plots = new();
    private HttpResponseMessage? _response;
    private JsonElement _catalog;

    public void Dispose() => _factory.Dispose();

    private HttpClient NewClient() => _factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost")
    });

    private async Task<(HttpClient Client, string Email)> UserAsync(string name)
    {
        if (_users.TryGetValue(name, out var known)) return known;

        var number = Interlocked.Increment(ref _sequence);
        var email = $"bdd{number}@gmail.com";
        var client = NewClient();
        var register = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            name,
            email,
            phone = $"9{number:D8}",
            birthdate = "03 May 2000",
            password = Password,
            dni = $"{number:D8}"
        });
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);

        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new { email, password = Password });
        login.EnsureSuccessStatusCode();
        var body = await login.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", body.GetProperty("accessToken").GetString());
        return _users[name] = (client, email);
    }

    private JsonElement CatalogPlot(string name) =>
        _catalog.EnumerateArray().Single(plot => plot.GetProperty("id").GetInt32() == _plots[name]["id"]!.GetValue<int>());

    [Given(@"que la agricultora ""(.*)"" publicó la parcela ""(.*)"" de ""(.*)"" en ""(.*)""")]
    public async Task GivenTheFarmerPublishedAPlot(string farmer, string plot, string crop, string place)
    {
        var (client, email) = await UserAsync(farmer);
        var id = Interlocked.Increment(ref _sequence);
        var payload = new JsonObject
        {
            ["id"] = id,
            ["name"] = plot,
            ["crop"] = crop,
            ["place"] = place,
            ["stage"] = "Published",
            ["progress"] = 0,
            ["status"] = "available",
            ["ownerEmail"] = email
        };
        (await client.PutAsJsonAsync($"/api/v1/mobile/plots/{id}", payload)).EnsureSuccessStatusCode();
        _plots[plot] = payload;
    }

    [Given(@"el comerciante ""(.*)"" financió la parcela ""(.*)""")]
    public async Task GivenTheMerchantFundedThePlot(string merchant, string plot)
    {
        var response = await FundAsync(merchant, plot);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [When(@"el comerciante ""(.*)"" consulta el catálogo de parcelas")]
    public async Task WhenTheMerchantReadsTheCatalog(string merchant)
    {
        var (client, _) = await UserAsync(merchant);
        _response = await client.GetAsync("/api/v1/mobile/plots");
        _response.EnsureSuccessStatusCode();
        _catalog = await _response.Content.ReadFromJsonAsync<JsonElement>();
    }

    [When(@"un visitante sin sesión consulta el catálogo de parcelas")]
    public async Task WhenAVisitorReadsTheCatalog()
    {
        _response = await NewClient().GetAsync("/api/v1/mobile/plots");
    }

    [Then(@"el catálogo muestra la parcela ""(.*)"" de ""(.*)"" en ""(.*)"" con el estado ""(.*)""")]
    public void ThenTheCatalogShowsThePlot(string plot, string crop, string place, string status)
    {
        var found = CatalogPlot(plot);
        Assert.Equal(plot, found.GetProperty("name").GetString());
        Assert.Equal(crop, found.GetProperty("crop").GetString());
        Assert.Equal(place, found.GetProperty("place").GetString());
        Assert.Equal(status, found.GetProperty("status").GetString());
    }

    [Then(@"la parcela ""(.*)"" pertenece a ""(.*)""")]
    public void ThenThePlotBelongsTo(string plot, string farmer)
    {
        Assert.Equal(_users[farmer].Email, CatalogPlot(plot).GetProperty("ownerEmail").GetString());
    }

    [Then(@"el comerciante ""(.*)"" no puede financiar la parcela ""(.*)""")]
    public async Task ThenTheMerchantCannotFundThePlot(string merchant, string plot)
    {
        var response = await FundAsync(merchant, plot);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Then(@"la API rechaza la consulta por falta de autenticación")]
    public void ThenTheApiRejectsTheRequest()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, _response!.StatusCode);
    }

    private async Task<HttpResponseMessage> FundAsync(string merchant, string plot)
    {
        var (client, email) = await UserAsync(merchant);
        var payload = _plots[plot].DeepClone().AsObject();
        payload["status"] = "funded";
        payload["fundedByEmail"] = email;
        var id = payload["id"]!.GetValue<int>();
        return await client.PutAsJsonAsync($"/api/v1/mobile/plots/{id}", payload);
    }
}
