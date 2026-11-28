namespace Arcana.Core;

public sealed partial class AccountClient
{
    public Task<GameAvailability> UpdateGameAvailability(GameAvailability update, CancellationToken token = default) =>
        Request<GameAvailability>(HttpMethod.Post, "account/management", update, token);

    public Task<AdvertisingSettings> Advertising(CancellationToken token = default) =>
        Request<AdvertisingSettings>(HttpMethod.Get, "account/advertising", null, token);
    public Task<AdvertisingSettings> UpdateAdvertising(AdvertisingUpdate update, CancellationToken token = default) =>
        Request<AdvertisingSettings>(HttpMethod.Post, "account/advertising", update, token);

    public Task<ShopResult> Shop(CancellationToken token = default) => ShopRequest(HttpMethod.Get, "account/shop", null, token);
    public Task<ShopResult> VerifyNoAds(string purchaseToken, CancellationToken token) =>
        ShopRequest(HttpMethod.Post, "account/shop/play/verify", new PlayNoAdsRequest(purchaseToken), token);
    public Task<ShopResult> VerifyStorePurchase(string productId, string purchaseToken, CancellationToken token) =>
        ShopRequest(HttpMethod.Post, "account/shop/play/purchase", new StorePurchaseRequest(productId, purchaseToken), token);
    public Task<ShopResult> BuyShopItem(ShopPurchaseRequest request, CancellationToken token = default) =>
        ShopRequest(HttpMethod.Post, "account/shop/buy", request, token);
    public Task<ShopResult> CompleteShopAd(ShopAdCompleteRequest request, CancellationToken token = default) =>
        ShopRequest(HttpMethod.Post, "account/shop/ad/complete", request, token);
    public Task<ShopResult> RefreshShopWithoutAd(string shopId, CancellationToken token = default) =>
        ShopRequest(HttpMethod.Post, "account/shop/refresh", new ShopAdRequest(shopId), token);

    private async Task<ShopResult> ShopRequest(HttpMethod method, string path, object? body, CancellationToken token)
    {
        var identity = CaptureIdentity();
        var result = await Request<ShopResult>(method, path, body, token, identity).ConfigureAwait(false);
        if (!ShopRules.Valid(result.Shop) || result.Profile == null || result.Profile.Gold < 0)
            throw new InvalidDataException("Respuesta de tienda inválida.");
        PublishProfile(result.Profile, identity.Generation, method == HttpMethod.Get ? identity.InventoryRevision : null);
        return result;
    }

    public async Task<ShopAdTicket> StartShopAd(string shopId, CancellationToken token = default)
    {
        var identity = CaptureIdentity();
        var ticket = await Request<ShopAdTicket>(HttpMethod.Post, "account/shop/ad/start", new ShopAdRequest(shopId), token, identity).ConfigureAwait(false);
        if (!Guid.TryParseExact(ticket.Id, "N", out _) || ticket.ShopId != shopId || ticket.ReadyAt >= ticket.ExpiresAt ||
            ticket.ExpiresAt <= DateTimeOffset.UtcNow || ticket.ExpiresAt > DateTimeOffset.UtcNow.AddMinutes(31))
            throw new InvalidDataException("Autorización de anuncio inválida.");
        return ticket;
    }
}
