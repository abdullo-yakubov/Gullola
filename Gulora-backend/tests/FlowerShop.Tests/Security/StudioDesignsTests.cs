using System.Security.Claims;
using FlowerShop.API.Controllers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FlowerShop.Tests.Security;

public class StudioDesignsTests
{
    private static StudioController As(TestDb t, Guid? userId)
    {
        var identity = userId is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId.Value.ToString())], "test");
        return new StudioController(t.Db)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) } }
        };
    }

    private static StudioController.SaveDesignRequest Design(string title, string json = "[]") =>
        new(title, json, "kraft", "champagne_gold", null, 100m, 20);

    [Fact]
    public async Task My_designs_returns_only_the_callers_designs()
    {
        using var t = new TestDb();
        var other = Guid.NewGuid();
        await As(t, t.UserId).SaveDesign(Design("mine"), default);
        await As(t, other).SaveDesign(Design("theirs"), default);
        await As(t, null).SaveDesign(Design("anonymous"), default);

        var ok = Assert.IsType<OkObjectResult>(await As(t, t.UserId).GetMyDesigns(default));
        var data = (IEnumerable<FlowerShop.Domain.Entities.CustomBouquetDesign>)
            ok.Value!.GetType().GetProperty("data")!.GetValue(ok.Value)!;

        Assert.Equal(["mine"], data.Select(d => d.Title));
        Assert.Equal(3, t.Db.CustomBouquetDesigns.Count());
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("")]
    public async Task Invalid_composition_json_is_rejected(string json)
    {
        using var t = new TestDb();
        var result = await As(t, null).SaveDesign(Design("x", json), default);
        Assert.IsType<BadRequestObjectResult>(result);
        Assert.Empty(t.Db.CustomBouquetDesigns);
    }

    [Fact]
    public async Task Oversized_composition_is_rejected()
    {
        using var t = new TestDb();
        var result = await As(t, null).SaveDesign(Design("x", "[\"" + new string('a', 25_000) + "\"]"), default);
        Assert.IsType<BadRequestObjectResult>(result);
    }
}
