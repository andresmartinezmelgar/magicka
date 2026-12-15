using Arcana.Core;
using Godot;
using System.Net;
using System.Text.Json;

namespace Arcana.Client;

public partial class Main
{
    private bool _shopSmoke;
    private int _shopSmokePhase;
    private ulong _shopSmokeStarted;
    private string _shopSmokeId = "", _shopBoughtId = "";
    private int _shopBoughtPrice;
    private long _shopGoldAfterPurchase;
    private int _shopCatalogueReads;
    private string? _shopCaptureDirectory;
    private ShopFixtureHandler? _shopFixture;

    private async void StartShopSmoke(string[] arguments)
    {
        _shopSmoke = true; _shopSmokeStarted = Time.GetTicksMsec();
        _shopCaptureDirectory = arguments.FirstOrDefault(a => a.StartsWith("--shop-captures=", StringComparison.Ordinal))?["--shop-captures=".Length..];
        if (!Ui.IsMobile)
        {
            string size = arguments.FirstOrDefault(a => a.StartsWith("--smoke-viewport=", StringComparison.Ordinal))?["--smoke-viewport=".Length..] ?? "1440x900";
            var parts = size.Split('x'); GetWindow().ContentScaleSize = new(int.Parse(parts[0]), int.Parse(parts[1])); GetWindow().Size = GetWindow().ContentScaleSize;
        }
        try
        {
            _shopFixture = new ShopFixtureHandler(); Accounts.Dispose(); Accounts = new AccountClient(new System.Net.Http.HttpClient(_shopFixture));
            await Accounts.SetFirebaseSession("demo-shop", "shop-fixture", "Comprador", "shop-fixture-token", DateTimeOffset.UtcNow.AddHours(1));
            _accountServerResolver = token => _shopFixture.Connected
                ? Task.FromResult("wss://shop.example/play")
                : Task.FromException<string>(new System.IO.IOException("Servidor de prueba desconectado."));
        }
        catch (Exception error) { GD.PrintErr("SHOP_SMOKE_FAILED: " + error); GetTree().Quit(1); }
    }
    private bool CheckShopSmoke()
    {
        if (!_shopSmoke) return false;
        void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
        try
        {
            if (Time.GetTicksMsec() - _shopSmokeStarted > 45000) throw new TimeoutException("La interfaz de tienda no completó sus operaciones.");
            if (_renderFrames % 6 != 0) return false;
            var shop = _itemShopPanel;
            Button Button(string name) => (Button)shop!.FindChild(name, true, false);
            void CheckUnavailable()
            {
                Check(shop != null && shop.Catalogue == null &&
                    ((GridContainer)shop.FindChild("ShopOffers", true, false)).GetChildCount() == (Accounts.SignedIn ? 0 : 1) &&
                    (Accounts.SignedIn || shop.FindChild("ShopProfileLogin", true, false) is Button) &&
                    !Button("ShopRefreshAd").Visible &&
                    shop.FindChild("ShopBuy_*", true, false) == null && Button("ShopRefreshAd").Disabled,
                    "La tienda desconectada conserva ofertas, permite comprar o no muestra su interfaz.");
            }
            if (_shopSmokePhase == 0)
            {
                if (!Accounts.SignedIn || _renderFrames < 20) return false;
                var entry = (Button)_launcher.FindChild("OptionANav7", true, false);
                Check(entry.IsVisibleInTree() && GetViewport().GetVisibleRect().Grow(1).Encloses(entry.GetGlobalRect()),
                    "El acceso a la tienda no es visible en la pantalla principal.");
                CaptureShop("01-inicio"); entry.EmitSignal(Godot.Button.SignalName.Pressed); _shopSmokePhase++; return false;
            }
            if (_shopSmokePhase == 1)
            {
                if (shop == null || shop.Busy) return false;
                AssertOptionAScreen("TIENDA_SIN_CONEXION", shop);
                CheckUnavailable(); Check(shop.Status.Contains("Sin conexión"), "Falta el aviso de tienda desconectada.");
                CaptureShop("02-sin-conexion"); _shopFixture!.Connected = true;
                NavigateOptionAMenu(0); _ = PreloadItemShop(); _shopSmokePhase = 10; return false;
            }
            if (_shopSmokePhase == 10)
            {
                if (PreparedShop == null) return false;
                Check(_itemShopPanel == null, "La precarga abrió la tienda por sí sola.");
                int reads = _shopFixture!.CatalogueReads;
                OpenItemShop();
                Check(_itemShopPanel!.Catalogue != null && !_itemShopPanel.Busy && _shopFixture.CatalogueReads == reads,
                    "Abrir la tienda no reutiliza inmediatamente las ofertas precargadas.");
                _shopSmokePhase = 2; return false;
            }
            if (_shopSmokePhase == 2)
            {
                if (shop?.Catalogue == null || shop.Busy) return false;
                var offersScroll = (ScrollContainer)shop.FindChild("ShopOffersScroll", true, false);
                float offersWidth = offersScroll.Size.X - offersScroll.GetVScrollBar().Size.X;
                Check(shop.Catalogue.Offers.Length == 6 && shop.Columns == (offersWidth >= 1100 ? 3 : offersWidth >= 600 ? 2 : 1), "No se muestran seis ofertas en columnas adaptadas.");
                AssertOptionAScreen("TIENDA_CONECTADA", shop);
                Check(shop.FindChild("PurchaseCelebration", true, false) == null,
                    "Consultar las ofertas reproduce una celebración sin compra.");
                foreach (string name in new[] { "ShopOffersScroll", "OptionANav0", "OptionANav4", "OptionANav7" })
                {
                    var control = (Control)shop.FindChild(name, true, false);
                    Check(GetViewport().GetVisibleRect().Grow(1).Encloses(control.GetGlobalRect()), name + " sale de la pantalla.");
                }
                _shopSmokeId = shop.Catalogue.Id; var offer = shop.Catalogue.Offers[0]; _shopBoughtId = offer.Item.Id; _shopBoughtPrice = offer.Price;
                offersScroll.EnsureControlVisible(Button("ShopBuy_" + _shopBoughtId));
                _shopSmokePhase = 210; return false;
            }
            if (_shopSmokePhase == 210)
            {
                Button("ShopArea1").EmitSignal(Godot.Button.SignalName.Pressed); _shopSmokePhase = 211; return false;
            }
            if (_shopSmokePhase == 211)
            {
                Check(((Control)shop!.FindChild("ShopGoldArea", true, false)).Visible &&
                    ((GridContainer)shop.FindChild("ShopGoldPacks", true, false)).GetChildCount() == 4,
                    "No se muestran los cuatro paquetes en el área de oro.");
                foreach (var product in StoreCatalogue.Products().Where(p => p.Gold > 0))
                    Check(Button("ShopProductBuy_" + product.Key).Disabled, "Una compra sin precio real está habilitada.");
                if (GetViewport().GetVisibleRect().Size.Y >= 520)
                    Check(((Control)shop.FindChild("ShopOffersScroll", true, false)).GetGlobalRect().Grow(1)
                        .Encloses(Button("ShopProductBuy_gold_1000").GetGlobalRect()), "La cabecera oculta la primera compra de oro.");
                CaptureShop("02-oro"); Button("ShopArea2").EmitSignal(Godot.Button.SignalName.Pressed); _shopSmokePhase = 212; return false;
            }
            if (_shopSmokePhase == 212)
            {
                Check(((Control)shop!.FindChild("ShopPassesArea", true, false)).Visible &&
                    ((GridContainer)shop.FindChild("ShopNoAdsPlans", true, false)).GetChildCount() == 3 && Button("ShopRestorePurchases").Disabled,
                    "Faltan los tres pases o se habilita una restauración sin Google Play.");
                if (GetViewport().GetVisibleRect().Size.Y >= 520)
                    Check(((Control)shop.FindChild("ShopOffersScroll", true, false)).GetGlobalRect().Grow(1)
                        .Encloses(Button("ShopProductBuy_no_ads_month").GetGlobalRect()),
                        "La cabecera oculta la primera compra de un pase: vista=" + ((Control)shop.FindChild("ShopOffersScroll", true, false)).GetGlobalRect() +
                        ", botón=" + Button("ShopProductBuy_no_ads_month").GetGlobalRect() + ", cuadrícula=" +
                        ((Control)shop.FindChild("ShopNoAdsPlans", true, false)).GetGlobalRect());
                CaptureShop("02-pases"); Button("ShopArea0").EmitSignal(Godot.Button.SignalName.Pressed); _shopSmokePhase = 213; return false;
            }
            if (_shopSmokePhase == 213)
            {
                ((ScrollContainer)shop!.FindChild("ShopOffersScroll", true, false)).EnsureControlVisible(Button("ShopBuy_" + _shopBoughtId));
                _shopSmokePhase = 20; return false;
            }
            if (_shopSmokePhase == 20)
            {
                Check(((Control)shop!.FindChild("ShopOffersScroll", true, false)).GetGlobalRect().Grow(1).Encloses(Button("ShopBuy_" + _shopBoughtId).GetGlobalRect()),
                    "El primer objeto no permite ver el botón de compra junto con sus atributos.");
                Check(Button("ShopRefreshAd").Disabled, "La renovación por anuncios está activa.");
                Button("ShopComparison_" + _shopBoughtId).EmitSignal(Godot.Button.SignalName.Pressed);
                Ui.VerifyDialog((AcceptDialog)shop.FindChild("ShopComparison", true, false));
                Check(((AcceptDialog)shop.FindChild("ShopComparison", true, false)).Visible &&
                    ((ElementTextLabel)shop.FindChild("ShopComparisonText", true, false)).Text.Contains("→"), "La tienda no muestra la comparación antes de comprar.");
                _shopSmokePhase = 21; return false;
            }
            if (_shopSmokePhase == 21)
            {
                var comparison = (AcceptDialog)shop!.FindChild("ShopComparison", true, false);
                var compared = shop.Catalogue!.Offers.Single(o => o.Item.Id == _shopBoughtId).Item;
                AssertItemDesign(comparison, compared, compared.UpgradeLevel);
                if (DisplayServer.GetName() != "headless")
                {
                    Check(GetViewport().GetVisibleRect().Grow(2).Encloses(new Rect2(comparison.Position, comparison.Size)), "Comparación sale de la pantalla.");
                    Check(new Rect2(Vector2.Zero, comparison.Size).Grow(2).Encloses(comparison.GetOkButton().GetGlobalRect()), "El botón de comparación queda fuera de su ventana.");
                }
                CaptureShop("03-comparacion"); shop.HandleBack();
                Check(!comparison.Visible, "Atrás no cierra la comparación.");
                _shopSmokePhase = 22; return false;
            }
            if (_shopSmokePhase == 22)
            {
                CaptureShop("03-ofertas"); Button("ShopBuy_" + _shopBoughtId).EmitSignal(Godot.Button.SignalName.Pressed);
                Button("ShopBuy_" + _shopBoughtId).EmitSignal(Godot.Button.SignalName.Pressed); _shopSmokePhase = 3; return false;
            }
            if (_shopSmokePhase == 3)
            {
                if (shop!.Busy) return false;
                Check(_shopFixture!.Purchases == 1 && Accounts.Profile!.Items.Single().Id == _shopBoughtId && Accounts.Profile.Gold == 10000 - _shopBoughtPrice &&
                    shop.Catalogue!.Offers[0].Sold && Button("ShopBuy_" + _shopBoughtId).Disabled, "La compra no actualiza el saldo o permite un cobro duplicado.");
                var celebration = shop.FindChild("PurchaseCelebration", true, false) as PurchaseCelebration;
                Check(celebration != null && celebration.IsVisibleInTree() && celebration.MouseFilter == Control.MouseFilterEnum.Ignore &&
                    GetViewport().GetVisibleRect().Grow(1).Encloses(((Control)celebration.FindChild("PurchaseCelebrationCard", true, false)).GetGlobalRect()),
                    $"La compra confirmada no muestra su celebración, bloquea gestos o sale de la pantalla. Visible {celebration?.IsVisibleInTree()}, tarjeta {(celebration?.FindChild("PurchaseCelebrationCard", true, false) as Control)?.GetGlobalRect()}, viewport {GetViewport().GetVisibleRect()}.");
                _shopGoldAfterPurchase = Accounts.Profile!.Gold;
                _shopCatalogueReads = _shopFixture.CatalogueReads;
                Button("ShopRefreshAd").EmitSignal(Godot.Button.SignalName.Pressed);
                Check(_shopFixture.AdRequests == 0 && shop.Catalogue!.Id == _shopSmokeId, "El botón de anuncios contactó con el servidor o renovó el catálogo.");
                CaptureShop("04-compra"); Button("OptionANav4").EmitSignal(Godot.Button.SignalName.Pressed); _shopSmokePhase++; return false;
            }
            if (_shopSmokePhase == 4)
            {
                if (_equipmentPanel?.Saving != false) return false;
                Check(_equipmentPanel.VisibleItems == 1 && _equipmentPanel.PreviewProfile!.Items.Single().Id == _shopBoughtId, "La pieza comprada no aparece en el inventario.");
                Check(_equipmentPanel.FindChild("EquipmentOpenShop", true, false) == null &&
                    !_equipmentPanel.FindChildren("*", "Button", true, false).OfType<Button>().Any(b => b.Text is "Servidor" or "Guardar configuración") &&
                    _equipmentPanel.FindChildren("*", "LineEdit", true, false).OfType<LineEdit>().All(l => l.Name == "EquipmentTeamName"), "El inventario conserva la tienda o la configuración manual del servidor.");
                NavigateOptionAMenu(0); _shopSmokePhase++; return false;
            }
            if (_shopSmokePhase == 5)
            {
                if (GodotObject.IsInstanceValid(_equipmentPanel) && !_equipmentPanel!.IsQueuedForDeletion()) return false;
                ((Button)_launcher.FindChild("OptionANav7", true, false)).EmitSignal(Godot.Button.SignalName.Pressed);
                _shopSmokePhase++; return false;
            }
            if (_shopSmokePhase == 6)
            {
                if (shop?.Catalogue == null || shop.Busy) return false;
                Check(shop.Catalogue.Id == _shopSmokeId && shop.Catalogue.Offers[0].Sold &&
                    _shopFixture!.CatalogueReads == _shopCatalogueReads,
                    "Cerrar y abrir volvió a consultar el catálogo o restauró la oferta comprada.");
                Check(shop.FindChild("PurchaseCelebration", true, false) == null,
                    "Abrir una compra anterior desde la caché vuelve a celebrarla.");
                _shopFixture!.Connected = false;
                Button("ShopBuy_" + shop.Catalogue.Offers.First(o => !o.Sold).Item.Id).EmitSignal(Godot.Button.SignalName.Pressed);
                _shopSmokePhase++; return false;
            }
            if (_shopSmokePhase == 7)
            {
                if (shop!.Busy) return false;
                CheckUnavailable(); Check(shop.Status.Contains("Sin conexión") && Accounts.Profile!.Gold == _shopGoldAfterPurchase && _shopFixture!.Purchases == 1,
                    "Una compra sin conexión gastó oro o conservó las ofertas.");
                Check(shop.FindChild("PurchaseCelebration", true, false) == null,
                    "La compra rechazada muestra una celebración de éxito.");
                CaptureShop("05-desconexion"); _shopFixture!.Connected = true; _shopFixture.Gold = 0;
                Button("ShopConnect").EmitSignal(Godot.Button.SignalName.Pressed); _shopSmokePhase++; return false;
            }
            if (_shopSmokePhase == 8)
            {
                if (shop!.Busy) return false;
                Check(Accounts.Profile!.Gold == 0 && shop.Catalogue!.Offers.All(o => Button("ShopBuy_" + o.Item.Id).Disabled), "Se permite comprar sin oro.");
                Check(Button("ShopRefreshAd").Disabled && _shopFixture!.AdRequests == 0, "Los anuncios están activos tras reconectar.");
                CaptureShop("06-sin-oro"); _shopFixture!.RenewalPhase = 1;
                Button("ShopConnect").EmitSignal(Godot.Button.SignalName.Pressed); _shopSmokePhase = 80; return false;
            }
            if (_shopSmokePhase == 80)
            {
                if (shop!.Busy || _shopFixture!.DailyRenewals == 0) return false;
                Check(shop.Catalogue != null && shop.Catalogue.Id != _shopSmokeId && shop.Catalogue.Revision == 2 &&
                    shop.Catalogue.Offers.All(o => !o.Sold) && Accounts.Profile!.Gold == 0 && Accounts.Profile.Items.Single().Id == _shopBoughtId,
                    "La tienda abierta no renueva sus seis ofertas con la hora del servidor o altera el oro y los objetos comprados.");
                _shopSmokePhase = 81; return false;
            }
            if (_shopSmokePhase == 81)
            {
                Check(_shopFixture!.DailyRenewals == 1 && _shopFixture.Purchases == 1 && _shopFixture.AdRequests == 0 && !shop!.Busy,
                    "La rotación diaria provoca consultas repetidas, compras o anuncios.");
                GD.Print("SHOP_DAILY_RENEWAL_OK: renovación automática con hora del servidor, seis ofertas nuevas y compras conservadas.");
                _ = Accounts.SignOut(); _shopSmokePhase = 9; return false;
            }
            if (_shopSmokePhase == 9)
            {
                if (Accounts.SignedIn || shop!.Catalogue != null) return false;
                CheckUnavailable(); Check(shop.Status.Contains("Inicia sesión") && shop.Wallet == "Oro de cuenta: —", "Cerrar sesión conserva datos de compra de la cuenta anterior.");
                Check(_engineLog.ErrorCount == 0, "Godot registró errores en la tienda.");
                _shopSmoke = false;
                CompleteMenuSmoke("SHOP_SMOKE_OK: acceso desde Inicio, interfaz sin conexión, compra única, saldo, inventario sin configuración, catálogo estable durante el día, renovación automática, desconexión, reconexión, cierre de sesión y anuncios desactivados.");
                return true;
            }
        }
        catch (Exception error) { CaptureShop("00-error"); GD.PrintErr("SHOP_SMOKE_FAILED: " + error); GetTree().Quit(1); return true; }
        return false;
    }
    private void CaptureShop(string name)
    {
        if (_shopCaptureDirectory == null || DisplayServer.GetName() == "headless") return;
        System.IO.Directory.CreateDirectory(_shopCaptureDirectory);
        var path = System.IO.Path.Combine(_shopCaptureDirectory, name + ".png");
        if (GetViewport().GetTexture().GetImage().SavePng(path) != Error.Ok) throw new System.IO.IOException("No se pudo guardar " + path);
        GD.Print("SHOP_CAPTURE_OK: " + name);
    }
    private sealed class ShopFixtureHandler : HttpMessageHandler
    {
        public long Gold = 10000;
        public int Purchases, AdRequests, RenewalPhase, DailyRenewals, CatalogueReads;
        public bool Connected;
        private ItemShop _shop = ShopRules.Generate(new(53));
        private DateTimeOffset _serverNow = DateTimeOffset.UtcNow;
        private readonly List<EquipmentItem> _items = [];
        private AccountProfile Profile => new("shop-fixture", "Comprador", Gold, 0, 0, new(), _items.ToArray());
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            string path = request.RequestUri!.AbsolutePath;
            if (path == "/account/shop" && request.Method == HttpMethod.Get) CatalogueReads++;
            if (path.StartsWith("/account/shop", StringComparison.Ordinal) && !Connected)
                throw new System.Net.Http.HttpRequestException("Servidor de prueba desconectado.");
            if (path == "/account/shop/buy")
            {
                var buy = Protocol.Deserialize<ShopPurchaseRequest>(await request.Content!.ReadAsStringAsync(token))!;
                var offer = _shop.Offers.Single(o => o.Item.Id == buy.ItemId);
                if (!offer.Sold) { Gold -= offer.Price; _items.Add(offer.Item); Purchases++; _shop = _shop with { Offers = _shop.Offers.Select(o => o.Item.Id == buy.ItemId ? o with { Sold = true } : o).ToArray() }; }
            }
            if (path.StartsWith("/account/shop/ad/", StringComparison.Ordinal))
            { AdRequests++; throw new InvalidOperationException("Los anuncios no deben invocarse desde la tienda."); }
            if (path == "/account/shop" && RenewalPhase == 1)
            {
                _serverNow = _shop.RefreshAt!.Value.AddMilliseconds(-250); RenewalPhase = 2;
            }
            else if (path == "/account/shop" && RenewalPhase == 2)
            {
                _serverNow = _shop.RefreshAt!.Value;
                _shop = ShopRules.Generate(new(89), checked(_shop.Revision + 1), _serverNow);
                RenewalPhase = 3; DailyRenewals++;
            }
            if (path.StartsWith("/account/shop", StringComparison.Ordinal)) return Json(new ShopResult(Profile, _shop, "Tienda conectada.", _serverNow));
            if (path.EndsWith("/items", StringComparison.Ordinal)) return Json(new { documents = _items.Select(FirestoreFixture.Document).ToArray() });
            if (path.EndsWith("/loadouts/active", StringComparison.Ordinal)) return Json(FirestoreFixture.Document(new EquipmentLoadout()));
            return Json(FirestoreFixture.Document(new { uid = Profile.Uid, name = Profile.Name, gold = Gold, wins = 0, losses = 0, itemCount = _items.Count, schemaVersion = 1 }));
        }
        private static HttpResponseMessage Json(object value) => new(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(value, Protocol.Json)) };
    }
}
